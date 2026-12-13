using System.Text.Json;
using Application.Common;
using Application.Quran;
using Domain.Quran;
using Microsoft.Extensions.Caching.Memory;

namespace Application.Study;

public sealed record TopicSuggestionDto(string Slug, string Title, string Description);

public sealed record TopicStudyRequest(string Topic);

public sealed record TopicVerseDto(
    string VerseKey,
    string SurahName,
    string ArabicText,
    string? Translation,
    string? TranslationSource,
    string? TafsirExcerpt,
    string? TafsirSource);

public sealed record OutlinePointDto(string Title, string Explanation, IReadOnlyList<string> VerseKeys);

public sealed record TopicOutlineDto(
    string Introduction,
    IReadOnlyList<OutlinePointDto> Points,
    IReadOnlyList<string> ReflectionQuestions,
    string ClosingReminder);

public sealed record TopicStudyDto(
    string Topic,
    bool IsSuggestedTopic,
    IReadOnlyList<TopicVerseDto> Verses,
    TopicOutlineDto? Outline,
    string Disclaimer,
    string? OutlineError = null);

public interface ITopicStudyService
{
    IReadOnlyList<TopicSuggestionDto> GetSuggestions();

    /// <summary>Finds verses on a topic (with their tafsir) and builds study notes from them.</summary>
    Task<TopicStudyDto> StudyAsync(TopicStudyRequest request, CancellationToken cancellationToken = default);
}

/// <summary>
/// Topic Study / Khutbah Prep. Two steps:
/// 1. Choose verses: hand-picked for suggested topics; for other topics the AI proposes
///    references, which are checked to exist and then fetched from the Quran Foundation.
/// 2. Build notes: the AI writes an outline using ONLY those verses and their tafsir,
///    and may only cite those verses.
/// </summary>
public sealed class TopicStudyService(
    IQuranContentProvider content,
    IAiTextGenerator ai,
    IMemoryCache cache,
    IClock clock) : ITopicStudyService
{
    public const int MinTopicLength = 3;
    public const int MaxTopicLength = 80;
    private const int MaxVerses = 6;
    private const int TafsirExcerptChars = 1_500;  // sent to the AI per verse
    private const int DisplayExcerptChars = 600;   // shown to the user per verse
    private static readonly TimeSpan CacheFor = TimeSpan.FromHours(12);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public const string Disclaimer =
        "Study notes to help you prepare. Not a finished khutbah. Every point is based only on the verses (and tafsir, where available) shown, but please check with a qualified scholar before teaching.";

    public IReadOnlyList<TopicSuggestionDto> GetSuggestions() =>
        TopicCatalog.ForWeek(clock.Today)
            .Select(t => new TopicSuggestionDto(t.Slug, t.Title, t.Description))
            .ToList();

    public async Task<TopicStudyDto> StudyAsync(TopicStudyRequest request, CancellationToken cancellationToken = default)
    {
        var topic = (request.Topic ?? string.Empty).Trim();
        if (topic.Length < MinTopicLength) throw new ValidationException("Please enter a topic, for example \"patience\".");
        if (topic.Length > MaxTopicLength) throw new ValidationException($"Please keep the topic under {MaxTopicLength} characters.");

        var curated = TopicCatalog.Find(topic);
        var displayTopic = curated?.Title ?? topic;
        var cacheKey = $"topic:{displayTopic.ToLowerInvariant()}";
        if (cache.TryGetValue(cacheKey, out TopicStudyDto? cached) && cached is not null) return cached;

        // Step 1: choose verses.
        var keys = curated is not null
            ? curated.VerseKeys.Select(k => VerseKey.TryParse(k, out var key) ? key : (VerseKey?)null).OfType<VerseKey>().ToList()
            : await ProposeVersesAsync(topic, cancellationToken);

        if (keys.Count == 0)
            throw new ValidationException("We couldn't find verses for this topic. Try another wording, or pick a suggested topic.");

        // Fetch the real text, translation and tafsir for every verse.
        var verses = (await Task.WhenAll(keys.Select(k => LoadVerseAsync(k, cancellationToken))))
            .OfType<LoadedVerse>()
            .ToList();

        // Every verse needs its translation. Tafsir is used wherever the source has it
        // (the Quran Foundation test environment only has part of the tafsir data).
        var grounded = verses.Where(v => v.Translation is not null).ToList();
        if (grounded.Count == 0)
            throw new ValidationException("We couldn't load the verses for this topic. Please try again or pick another topic.");

        // Step 2: build the outline from those sources only. If the AI fails, still give the
        // verses and tafsir (they're useful on their own) and let the user try the outline again.
        TopicOutlineDto? outline = null;
        string? outlineError = null;
        try
        {
            outline = await BuildOutlineAsync(displayTopic, grounded, cancellationToken);
        }
        catch (AiUnavailableException ex)
        {
            outlineError = ex.Message;
        }

        var result = new TopicStudyDto(
            displayTopic,
            curated is not null,
            verses.Select(v => new TopicVerseDto(
                v.Key.ToString(),
                SurahMetadata.GetName(v.Key.Surah),
                v.ArabicText,
                v.Translation?.Text,
                v.Translation?.SourceName,
                v.TafsirText is null ? null : Truncate(v.TafsirText, DisplayExcerptChars),
                v.TafsirSource)).ToList(),
            outline,
            Disclaimer,
            outlineError);

        // Only keep complete notes; a missing outline should be retried, not cached.
        if (outline is not null) cache.Set(cacheKey, result, CacheFor);
        return result;
    }

    private async Task<List<VerseKey>> ProposeVersesAsync(string topic, CancellationToken cancellationToken)
    {
        var json = await ai.GenerateJsonAsync(new AiRequest(
            StudyPrompts.FindVersesSystem,
            StudyPrompts.FindVersesUser(topic),
            StudyPrompts.FindVersesSchema,
            Temperature: 0.1,
            MaxOutputTokens: 2048), cancellationToken);

        var answer = Parse<FindVersesAnswer>(json);
        if (!answer.IsSuitableTopic)
            throw new ValidationException("That doesn't look like a Quran study topic. Try something like \"patience\" or \"honesty\".");

        // The AI only suggests references: each one must be a real verse, and its text
        // will come from the Quran Foundation, never from the AI.
        return (answer.VerseKeys ?? [])
            .Select(k => VerseKey.TryParse(k, out var key) ? key : (VerseKey?)null)
            .OfType<VerseKey>()
            .Distinct()
            .Take(MaxVerses)
            .ToList();
    }

    private async Task<LoadedVerse?> LoadVerseAsync(VerseKey key, CancellationToken cancellationToken)
    {
        var verseTask = content.GetVerseWithTranslationAsync(key, cancellationToken);
        var tafsirTask = content.GetTafsirAsync(key, cancellationToken);
        await Task.WhenAll(verseTask, tafsirTask);

        var verse = await verseTask;
        if (verse is null) return null;

        var tafsir = await tafsirTask;
        return new LoadedVerse(
            key,
            verse.Value.Verse.ArabicText,
            verse.Value.Translation,
            tafsir is null ? null : StudyAssistantService.HtmlToText(tafsir.Html),
            tafsir?.SourceName);
    }

    private async Task<TopicOutlineDto> BuildOutlineAsync(string topic, List<LoadedVerse> verses, CancellationToken cancellationToken)
    {
        var json = await ai.GenerateJsonAsync(new AiRequest(
            StudyPrompts.OutlineSystem,
            StudyPrompts.OutlineUser(topic, verses.Select(v => (
                v.Key.ToString(),
                v.Translation!.Text,
                v.TafsirText is null ? NoTafsir : Truncate(v.TafsirText, TafsirExcerptChars),
                v.TafsirSource ?? "none"))),
            StudyPrompts.OutlineSchema,
            Temperature: 0.3,
            MaxOutputTokens: 4096), cancellationToken);

        var answer = Parse<OutlineAnswer>(json);
        var allowed = verses.Select(v => v.Key.ToString()).ToHashSet();

        // Keep only points that cite verses we actually provided.
        var points = (answer.Points ?? [])
            .Select(p => new OutlinePointDto(
                Clean(p.Title),
                Clean(p.Explanation),
                (p.VerseKeys ?? []).Select(k => k.Trim()).Where(allowed.Contains).Distinct().ToList()))
            .Where(p => p.Title.Length > 0 && p.Explanation.Length > 0 && p.VerseKeys.Count > 0)
            .Take(3)
            .ToList();

        if (points.Count == 0 || string.IsNullOrWhiteSpace(answer.Introduction))
            throw new AiUnavailableException("The AI couldn't build notes for this topic. Please try again.");

        return new TopicOutlineDto(
            Clean(answer.Introduction),
            points,
            (answer.ReflectionQuestions ?? []).Select(Clean).Where(q => q.Length > 0).Take(3).ToList(),
            Clean(answer.ClosingReminder));
    }

    private const string NoTafsir = "(No tafsir is available for this verse. Use only its translation.)";

    private static string Clean(string? text) => StudyAssistantService.StripArabic((text ?? string.Empty).Trim());

    private static string Truncate(string text, int max) => text.Length <= max ? text : text[..max].TrimEnd() + " …";

    private static T Parse<T>(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(json, Json)
                   ?? throw new AiUnavailableException("The AI returned an empty answer. Please try again.");
        }
        catch (JsonException ex)
        {
            throw new AiUnavailableException("The AI returned an answer in an unexpected format. Please try again.", ex);
        }
    }

    private sealed record LoadedVerse(VerseKey Key, string ArabicText, VerseTranslation? Translation, string? TafsirText, string? TafsirSource);

    private sealed record FindVersesAnswer(bool IsSuitableTopic, List<string>? VerseKeys);

    private sealed record OutlineAnswer(string? Introduction, List<PointAnswer>? Points, List<string>? ReflectionQuestions, string? ClosingReminder);

    private sealed record PointAnswer(string? Title, string? Explanation, List<string>? VerseKeys);
}
