using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Application.Common;
using Application.Quran;
using Domain.Quran;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Application.Study;

public sealed record ExplainRequest(string VerseKey, string? Question);

public sealed record ExplanationDto(
    string VerseKey,
    string? Question,
    string Explanation,
    IReadOnlyList<string> KeyPoints,
    bool IsRulingRequest,
    bool AnsweredFromSources,
    string TafsirSource,
    string? TranslationSource);

public sealed record ReflectionPromptsDto(string StartVerseKey, string EndVerseKey, IReadOnlyList<string> Prompts, bool Generated);

public interface IStudyAssistantService
{
    /// <summary>Explains a verse (or answers a question about it) using only its tafsir.</summary>
    Task<ExplanationDto> ExplainAsync(ExplainRequest request, CancellationToken cancellationToken = default);

    /// <summary>Three personal reflection questions for a passage.</summary>
    Task<ReflectionPromptsDto> GetReflectionPromptsAsync(VerseRange range, CancellationToken cancellationToken = default);
}

public sealed partial class StudyAssistantService(
    IQuranContentProvider content,
    IAiTextGenerator ai,
    IMemoryCache cache,
    ILogger<StudyAssistantService> logger) : IStudyAssistantService
{
    public const int MaxQuestionLength = 300;
    private const int MaxTafsirChars = 12_000;
    private const int MaxPassageChars = 8_000;
    private static readonly TimeSpan CacheFor = TimeSpan.FromHours(12);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // Used if the AI is unavailable, so a session can always be finished.
    private static readonly string[] FallbackPrompts =
    [
        "Which verse in this passage stood out to you most today, and why?",
        "What is one thing this passage teaches about Allah that you want to remember?",
        "What is one small, practical step you could take this week in light of this passage?",
    ];

    public async Task<ExplanationDto> ExplainAsync(ExplainRequest request, CancellationToken cancellationToken = default)
    {
        if (!VerseKey.TryParse(request.VerseKey, out var key))
            throw new ValidationException($"'{request.VerseKey}' is not a valid verse.");

        var question = string.IsNullOrWhiteSpace(request.Question) ? null : request.Question.Trim();
        if (question is { Length: > MaxQuestionLength })
            throw new ValidationException($"Please keep your question under {MaxQuestionLength} characters.");

        // Plain explanations are the same for everyone, so cache them (saves the free AI quota).
        if (question is null && cache.TryGetValue(ExplainCacheKey(key), out ExplanationDto? cached) && cached is not null)
            return cached;

        var verseTask = content.GetVerseWithTranslationAsync(key, cancellationToken);
        var tafsirTask = content.GetTafsirAsync(key, cancellationToken);
        await Task.WhenAll(verseTask, tafsirTask);

        var verse = await verseTask ?? throw new NotFoundException($"Verse {key} was not found.");
        var tafsir = await tafsirTask;
        var translation = verse.Translation;

        // Grounding rule: no tafsir means no AI explanation.
        if (tafsir is null)
        {
            return new ExplanationDto(key.ToString(), question,
                "There is no tafsir available for this verse yet, so Tadabbur AI won't explain it. Please read the translation, or ask a knowledgeable teacher.",
                [], false, false, "None", translation?.SourceName);
        }

        var prompt = new AiRequest(
            StudyPrompts.ExplainSystem,
            StudyPrompts.ExplainUser(
                key.ToString(),
                translation?.Text ?? "(no translation available)",
                translation?.SourceName ?? "none",
                Truncate(HtmlToText(tafsir.Html), MaxTafsirChars),
                tafsir.SourceName,
                question),
            StudyPrompts.ExplainSchema,
            Temperature: 0.2,
            MaxOutputTokens: 4096); // room for the model's internal "thinking" as well as the answer

        var answer = Parse<ExplainAnswer>(await ai.GenerateJsonAsync(prompt, cancellationToken));
        var explanation = (answer.Explanation ?? string.Empty).Trim();
        if (explanation.Length == 0) throw new AiUnavailableException("The AI returned an empty answer. Please try again.");

        var result = new ExplanationDto(
            key.ToString(),
            question,
            StripArabic(explanation),
            (answer.KeyPoints ?? []).Select(p => StripArabic(p.Trim())).Where(p => p.Length > 0).Take(3).ToList(),
            answer.IsRulingRequest,
            answer.AnsweredFromSources,
            tafsir.SourceName,
            translation?.SourceName);

        if (question is null) cache.Set(ExplainCacheKey(key), result, CacheFor);
        return result;
    }

    public async Task<ReflectionPromptsDto> GetReflectionPromptsAsync(VerseRange range, CancellationToken cancellationToken = default)
    {
        if (range.Count > 100) throw new ValidationException("A passage can have at most 100 verses.");

        var cacheKey = $"reflect:{range}";
        if (cache.TryGetValue(cacheKey, out ReflectionPromptsDto? cached) && cached is not null) return cached;

        try
        {
            var passage = await content.GetPassageAsync(range, cancellationToken);
            var verses = passage
                .Where(v => v.Translation is not null)
                .Select(v => (v.VerseKey, Truncate(v.Translation!.Text, 1_000)))
                .ToList();

            // Keep the prompt within budget for long portions.
            var budget = MaxPassageChars;
            var limited = verses.TakeWhile(v => (budget -= v.Item2.Length) >= 0).ToList();
            if (limited.Count == 0) return Fallback(range);

            var prompt = new AiRequest(
                StudyPrompts.ReflectSystem,
                StudyPrompts.ReflectUser(range.ToString(), limited),
                StudyPrompts.ReflectSchema,
                Temperature: 0.6,
                MaxOutputTokens: 2048);

            var answer = Parse<ReflectAnswer>(await ai.GenerateJsonAsync(prompt, cancellationToken));
            var prompts = (answer.Prompts ?? [])
                .Select(p => StripArabic(p.Trim()))
                .Where(p => p.Length is > 0 and <= 300)
                .Take(3)
                .ToList();

            if (prompts.Count < 3) return Fallback(range);

            var result = new ReflectionPromptsDto(range.Start.ToString(), range.End.ToString(), prompts, Generated: true);
            cache.Set(cacheKey, result, CacheFor);
            return result;
        }
        catch (Exception ex) when (ex is AiUnavailableException or QuranContentUnavailableException)
        {
            // Reflection should never be blocked by the AI being down.
            logger.LogWarning(ex, "Using fallback reflection prompts for {Range}", range);
            return Fallback(range);
        }
    }

    private static ReflectionPromptsDto Fallback(VerseRange range) =>
        new(range.Start.ToString(), range.End.ToString(), FallbackPrompts, Generated: false);

    private static string ExplainCacheKey(VerseKey key) => $"explain:{key}";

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

    /// <summary>Tafsir arrives as HTML; the model only needs the text.</summary>
    internal static string HtmlToText(string html)
    {
        var withBreaks = BlockEndRegex().Replace(html, "\n");
        var noTags = TagRegex().Replace(withBreaks, string.Empty);
        var decoded = WebUtility.HtmlDecode(noTags);
        return BlankLinesRegex().Replace(decoded, "\n\n").Trim();
    }

    private static string Truncate(string text, int max) =>
        text.Length <= max ? text : text[..max] + " …";

    /// <summary>Safety net for rule 3: the app never shows Arabic produced by the AI.</summary>
    internal static string StripArabic(string text) =>
        MultiSpaceRegex().Replace(ArabicRegex().Replace(text, string.Empty), " ").Trim();

    private sealed record ExplainAnswer(string? Explanation, List<string>? KeyPoints, bool IsRulingRequest, bool AnsweredFromSources);

    private sealed record ReflectAnswer(List<string>? Prompts);

    [GeneratedRegex(@"</(p|h[1-6]|div|li)>|<br\s*/?>", RegexOptions.IgnoreCase)]
    private static partial Regex BlockEndRegex();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex TagRegex();

    [GeneratedRegex(@"\n\s*\n+")]
    private static partial Regex BlankLinesRegex();

    [GeneratedRegex(@"[؀-ۿݐ-ݿࢠ-ࣿﭐ-﷿ﹰ-﻿]+")]
    private static partial Regex ArabicRegex();

    [GeneratedRegex(@"[ \t]{2,}")]
    private static partial Regex MultiSpaceRegex();
}
