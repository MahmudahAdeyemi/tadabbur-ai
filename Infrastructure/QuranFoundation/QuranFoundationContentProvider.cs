using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Application.Quran;
using Domain.Quran;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Infrastructure.QuranFoundation;

/// <summary>Implements IQuranContentProvider using the Quran Foundation Content API v4.</summary>
public sealed partial class QuranFoundationContentProvider(
    HttpClient httpClient,
    IOptions<QuranFoundationOptions> options,
    IMemoryCache cache) : IQuranContentProvider
{
    // Quran text, translations and tafsir don't change, so short-term caching is safe
    // and keeps the app fast during a session.
    private static readonly TimeSpan CacheFor = TimeSpan.FromHours(6);
    private const int MaxPerPage = 50; // Quran Foundation limit for by_chapter

    public Task<(VerseText Verse, VerseTranslation? Translation)?> GetVerseWithTranslationAsync(
        VerseKey key, CancellationToken cancellationToken = default) =>
        Cached($"qf:verse:{key}", () => FetchVerseWithTranslationAsync(key, cancellationToken));

    public Task<VerseTafsir?> GetTafsirAsync(VerseKey key, CancellationToken cancellationToken = default) =>
        Cached($"qf:tafsir:{key}", () => FetchTafsirAsync(key, cancellationToken));

    public async Task<IReadOnlyList<PassageVerseDto>> GetPassageAsync(VerseRange range, CancellationToken cancellationToken = default)
    {
        var verses = new List<PassageVerseDto>(range.Count);

        // A passage can run across surahs; fetch each surah's part separately.
        foreach (var part in range.Verses().GroupBy(v => v.Surah))
        {
            var surah = part.Key;
            var first = part.Min(v => v.Verse);
            var last = part.Max(v => v.Verse);

            var firstPage = (first - 1) / MaxPerPage + 1;
            var lastPage = (last - 1) / MaxPerPage + 1;

            var pages = await Task.WhenAll(Enumerable.Range(firstPage, lastPage - firstPage + 1)
                .Select(page => Cached($"qf:chapter:{surah}:{page}", () => FetchChapterPageAsync(surah, page, cancellationToken))));

            verses.AddRange(pages
                .SelectMany(p => p)
                .Where(v => v.Verse >= first && v.Verse <= last)
                .OrderBy(v => v.Verse));
        }

        return verses;
    }

    private async Task<IReadOnlyList<PassageVerseDto>> FetchChapterPageAsync(int surah, int page, CancellationToken cancellationToken)
    {
        var opts = options.Value;
        var url = $"verses/by_chapter/{surah}?translations={opts.TranslationId}&fields=text_uthmani&per_page={MaxPerPage}&page={page}";

        var data = await GetAsync<ChapterVersesResponse>(url, cancellationToken);
        return (data?.Verses ?? [])
            .Where(v => !string.IsNullOrWhiteSpace(v.TextUthmani))
            .Select(v =>
            {
                var t = v.Translations?.FirstOrDefault();
                return new PassageVerseDto(
                    v.VerseKey,
                    surah,
                    v.VerseNumber,
                    v.TextUthmani!, // Arabic is passed through untouched.
                    t?.Text is null ? null : new VerseTranslation(CleanTranslation(t.Text), t.ResourceName ?? opts.TranslationName));
            })
            .ToList();
    }

    private async Task<T> Cached<T>(string key, Func<Task<T>> fetch)
    {
        if (cache.TryGetValue(key, out T? hit) && hit is not null) return hit;

        var value = await fetch();
        if (value is not null) cache.Set(key, value, CacheFor);
        return value;
    }

    private async Task<(VerseText Verse, VerseTranslation? Translation)?> FetchVerseWithTranslationAsync(
        VerseKey key, CancellationToken cancellationToken)
    {
        var opts = options.Value;
        var url = $"verses/by_key/{key}?translations={opts.TranslationId}&fields=text_uthmani";

        var data = await GetAsync<VerseByKeyResponse>(url, cancellationToken);
        var verse = data?.Verse;
        if (verse is null || string.IsNullOrWhiteSpace(verse.TextUthmani)) return null;

        var t = verse.Translations?.FirstOrDefault();
        VerseTranslation? translation = t?.Text is null
            ? null
            : new VerseTranslation(CleanTranslation(t.Text), t.ResourceName ?? opts.TranslationName);

        // Arabic text is passed through untouched.
        return (new VerseText(verse.VerseKey, verse.TextUthmani), translation);
    }

    private async Task<VerseTafsir?> FetchTafsirAsync(VerseKey key, CancellationToken cancellationToken)
    {
        var url = $"tafsirs/{options.Value.TafsirId}/by_ayah/{key}";

        var data = await GetAsync<TafsirByAyahResponse>(url, cancellationToken);
        var tafsir = data?.Tafsir;
        if (tafsir is null || string.IsNullOrWhiteSpace(tafsir.Text)) return null;

        return new VerseTafsir(tafsir.Text, tafsir.ResourceName ?? "Tafsir");
    }
    public async Task<IReadOnlyList<TranslationResource>> GetTranslationResourcesAsync(
        string? language, CancellationToken cancellationToken = default)
    {
        var data = await GetAsync<TranslationResourcesResponse>("resources/translations", cancellationToken);
        var items = data?.Translations ?? [];

        return items
            .Where(t => string.IsNullOrWhiteSpace(language)
                        || string.Equals(t.LanguageName, language, StringComparison.OrdinalIgnoreCase))
            .Select(t => new TranslationResource(
                t.Id,
                t.Name ?? $"Translation #{t.Id}",
                t.AuthorName,
                t.LanguageName ?? "unknown"))
            .OrderBy(t => t.LanguageName)
            .ThenBy(t => t.Name)
            .ToList();
    }

    private async Task<T?> GetAsync<T>(string url, CancellationToken cancellationToken) where T : class
    {
        HttpResponseMessage response;
        try
        {
            response = await httpClient.GetAsync(url, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new QuranContentUnavailableException("Could not reach the Quran Foundation API.", ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new QuranContentUnavailableException("The Quran Foundation API took too long to answer.", ex);
        }

        using (response)
        {
            if (response.StatusCode == HttpStatusCode.NotFound) return null;

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new QuranContentUnavailableException(
                    $"Quran Foundation API returned {(int)response.StatusCode} for '{url}': {body}");
            }

            return await response.Content.ReadFromJsonAsync<T>(cancellationToken);
        }
    }

    /// <summary>Removes footnote markers like &lt;sup foot_note=...&gt;1&lt;/sup&gt; and any other tags from a translation.</summary>
    private static string CleanTranslation(string text)
    {
        var withoutFootnotes = FootnoteRegex().Replace(text, string.Empty);
        return TagRegex().Replace(withoutFootnotes, string.Empty).Trim();
    }

    [GeneratedRegex(@"<sup[^>]*>.*?</sup>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex FootnoteRegex();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex TagRegex();
}