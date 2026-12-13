using Application.Common;
using Application.Memorisation;
using Application.Quran;
using Domain.Quran;

namespace Application.Reader;

public sealed record SurahListItemDto(
    int Number,
    string Name,
    string ArabicName,
    string Meaning,
    string RevelationPlace,
    int VerseCount,
    int StartPage,
    int Juz);

public sealed record ReaderVerseDto(
    string VerseKey,
    int Verse,
    string ArabicText,
    string? Translation,
    string? AudioUrl,
    int Page);

public sealed record ReaderChunkDto(
    SurahListItemDto Surah,
    int From,
    int To,
    int? NextFrom,
    int? PreviousFrom,
    bool ShowBismillah,
    string? TranslationName,
    string? ReciterName,
    IReadOnlyList<ReaderVerseDto> Verses);

public interface IReaderService
{
    IReadOnlyList<SurahListItemDto> ListSurahs();
    Task<ReaderChunkDto> GetChunkAsync(int surah, int? from, CancellationToken cancellationToken = default);
}

/// <summary>A normal Quran reader: the list of surahs, and a surah read in chunks with translation and recitation.</summary>
public sealed class ReaderService(IVerseStudyService verses, IRecitationAudio audio) : IReaderService
{
    /// <summary>Verses loaded at a time while reading.</summary>
    public const int ChunkSize = 40;

    private static readonly IReadOnlyList<SurahListItemDto> Surahs =
        Enumerable.Range(1, SurahMetadata.SurahCount).Select(ToItem).ToList();

    public IReadOnlyList<SurahListItemDto> ListSurahs() => Surahs;

    public async Task<ReaderChunkDto> GetChunkAsync(int surah, int? from, CancellationToken cancellationToken = default)
    {
        if (!SurahMetadata.IsValidSurah(surah)) throw new ValidationException("Please choose a surah between 1 and 114.");

        var count = SurahMetadata.GetVerseCount(surah);
        var start = from ?? 1;
        if (start < 1 || start > count)
            throw new ValidationException($"{SurahMetadata.GetName(surah)} has {count} verses. Choose a verse from 1 to {count}.");

        var end = Math.Min(count, start + ChunkSize - 1);
        var passage = await verses.GetPassageAsync(
            VerseRange.Create(VerseKey.Create(surah, start), VerseKey.Create(surah, end)), cancellationToken);

        var items = passage.Select(v =>
            {
                var key = VerseKey.Create(v.Surah, v.Verse);
                return new ReaderVerseDto(v.VerseKey, v.Verse, v.ArabicText, v.Translation?.Text, audio.UrlFor(key), MushafPages.PageOf(key));
            })
            .ToList();

        return new ReaderChunkDto(
            Surahs[surah - 1],
            start,
            end,
            end < count ? end + 1 : null,
            start > 1 ? Math.Max(1, start - ChunkSize) : null,
            // Al-Fatihah's bismillah is its first verse; At-Tawbah has none.
            ShowBismillah: start == 1 && surah is not 1 and not 9,
            passage.Select(v => v.Translation?.SourceName).FirstOrDefault(s => s is not null),
            items.Any(v => v.AudioUrl is not null) ? audio.ReciterName : null,
            items);
    }

    private static SurahListItemDto ToItem(int surah)
    {
        var startPage = MushafPages.PageOf(VerseKey.Create(surah, 1));
        return new SurahListItemDto(
            surah,
            SurahMetadata.GetName(surah),
            SurahInfo.GetArabicName(surah),
            SurahInfo.GetMeaning(surah),
            SurahInfo.GetRevelationPlace(surah),
            SurahMetadata.GetVerseCount(surah),
            startPage,
            MushafPages.JuzOfPage(startPage));
    }
}
