using Application.Memorisation;
using Domain.Quran;
using Microsoft.Extensions.Options;

namespace Infrastructure.Recitation;

public sealed class RecitationOptions
{
    public const string SectionName = "Recitation";

    /// <summary>
    /// Folder of per-verse MP3 files on the Quran Foundation audio CDN, e.g.
    /// https://verses.quran.foundation/Alafasy/mp3/ (files are named SSSVVV.mp3, like 001001.mp3).
    /// Leave empty to turn audio off.
    /// </summary>
    public string BaseUrl { get; set; } = "https://verses.quran.foundation/Alafasy/mp3/";

    public string ReciterName { get; set; } = "Mishary Rashid Alafasy";
}

/// <summary>Builds the URL of a verse's recitation. The browser plays it directly.</summary>
public sealed class RecitationAudio(IOptions<RecitationOptions> options) : IRecitationAudio
{
    public string ReciterName => options.Value.ReciterName;

    public string? UrlFor(VerseKey verse)
    {
        var baseUrl = options.Value.BaseUrl;
        if (string.IsNullOrWhiteSpace(baseUrl)) return null;
        return $"{baseUrl.TrimEnd('/')}/{verse.Surah:D3}{verse.Verse:D3}.mp3";
    }
}
