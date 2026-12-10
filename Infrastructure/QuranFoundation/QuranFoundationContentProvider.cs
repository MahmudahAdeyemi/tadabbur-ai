using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Application.Quran;
using Domain.Quran;
using Microsoft.Extensions.Options;

namespace Infrastructure.QuranFoundation;

/// <summary>Implements IQuranContentProvider using the Quran Foundation Content API v4.</summary>
public sealed partial class QuranFoundationContentProvider(
    HttpClient httpClient,
    IOptions<QuranFoundationOptions> options) : IQuranContentProvider
{
    public async Task<(VerseText Verse, VerseTranslation? Translation)?> GetVerseWithTranslationAsync(
        VerseKey key, CancellationToken cancellationToken = default)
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

    public async Task<VerseTafsir?> GetTafsirAsync(VerseKey key, CancellationToken cancellationToken = default)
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