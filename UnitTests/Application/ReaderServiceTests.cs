using Application.Common;
using Application.Memorisation;
using Application.Quran;
using Application.Reader;
using Domain.Quran;

namespace UnitTests.Application;

public class ReaderServiceTests
{
    private sealed class FakeVerses : IVerseStudyService
    {
        public Task<VerseStudyDto?> GetVerseStudyAsync(VerseKey key, CancellationToken ct = default) => Task.FromResult<VerseStudyDto?>(null);
        public Task<IReadOnlyList<PassageVerseDto>> GetPassageAsync(VerseRange range, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<PassageVerseDto>>(range.Verses()
                .Select(v => new PassageVerseDto(v.ToString(), v.Surah, v.Verse, "نص", new VerseTranslation("text", "Abdel Haleem"))).ToList());
    }

    private sealed class FakeAudio : IRecitationAudio
    {
        public string ReciterName => "Alafasy";
        public string? UrlFor(VerseKey verse) => $"https://cdn/{verse.Surah:D3}{verse.Verse:D3}.mp3";
    }

    private static ReaderService Create() => new(new FakeVerses(), new FakeAudio());

    [Fact]
    public void Surah_list_has_names_meanings_and_pages()
    {
        var list = Create().ListSurahs();
        Assert.Equal(114, list.Count);
        Assert.Equal(6236, list.Sum(s => s.VerseCount));
        var kahf = list[17];
        Assert.Equal("The Cave", kahf.Meaning);
        Assert.Equal("Meccan", kahf.RevelationPlace);
        Assert.Equal(293, kahf.StartPage);
        Assert.Equal(15, kahf.Juz);
        Assert.Equal("Medinan", list[1].RevelationPlace);
        Assert.Equal(86, list.Count(s => s.RevelationPlace == "Meccan"));
    }

    [Fact]
    public async Task Long_surah_is_read_in_chunks()
    {
        var first = await Create().GetChunkAsync(2, null);
        Assert.Equal((1, 40, 41), (first.From, first.To, first.NextFrom));
        Assert.Null(first.PreviousFrom);
        Assert.True(first.ShowBismillah);
        Assert.Equal(40, first.Verses.Count);
        Assert.Equal("https://cdn/002001.mp3", first.Verses[0].AudioUrl);
        Assert.Equal(2, first.Verses[0].Page);
        Assert.Equal("Abdel Haleem", first.TranslationName);

        var later = await Create().GetChunkAsync(2, 255);
        Assert.Equal((255, 286, (int?)null, (int?)215), (later.From, later.To, later.NextFrom, later.PreviousFrom));
        Assert.False(later.ShowBismillah);
    }

    [Fact]
    public async Task No_separate_bismillah_for_al_fatihah_and_at_tawbah()
    {
        Assert.False((await Create().GetChunkAsync(1, null)).ShowBismillah);
        Assert.False((await Create().GetChunkAsync(9, null)).ShowBismillah);
        Assert.True((await Create().GetChunkAsync(114, null)).ShowBismillah);
    }

    [Fact]
    public async Task Invalid_requests_are_rejected()
    {
        await Assert.ThrowsAsync<ValidationException>(() => Create().GetChunkAsync(115, null));
        await Assert.ThrowsAsync<ValidationException>(() => Create().GetChunkAsync(1, 8));
        await Assert.ThrowsAsync<ValidationException>(() => Create().GetChunkAsync(1, 0));
    }
}
