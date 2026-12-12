using Domain.Quran;
using Domain.Revision;

namespace UnitTests.Domain;

public class MushafPagesTests
{
    [Fact]
    public void Pages_cover_every_verse_once_in_order()
    {
        var expected = 0;
        for (var page = 1; page <= MushafPages.PageCount; page++)
        {
            var range = MushafPages.GetPageRange(page);
            Assert.Equal(expected, range.Start.GlobalIndex);
            expected = range.End.GlobalIndex + 1;
        }
        Assert.Equal(SurahMetadata.TotalVerses, expected);
    }

    [Theory]
    [InlineData(1, 1, 1, 1, 7)]       // Al-Fatihah is page 1
    [InlineData(2, 2, 1, 2, 5)]       // page 2 is Al-Baqarah 1–5
    [InlineData(562, 67, 1, 67, 12)]  // Al-Mulk begins page 562
    [InlineData(604, 112, 1, 114, 6)] // last page: Al-Ikhlas to An-Nas
    public void Known_pages_have_the_right_verses(int page, int fromSurah, int fromVerse, int toSurah, int toVerse)
    {
        var range = MushafPages.GetPageRange(page);
        Assert.Equal(VerseKey.Create(fromSurah, fromVerse), range.Start);
        Assert.Equal(VerseKey.Create(toSurah, toVerse), range.End);
    }

    [Fact]
    public void Juz_have_the_standard_pages()
    {
        Assert.Equal(Enumerable.Range(1, 21), MushafPages.PagesInJuz(1));
        Assert.Equal(582, MushafPages.PagesInJuz(30)[0]); // Juz 'Amma starts on page 582
        Assert.Equal(MushafPages.PageCount, Enumerable.Range(1, 30).Sum(j => MushafPages.PagesInJuz(j).Count));
        Assert.Equal(30, MushafPages.JuzOfPage(604));
    }

    [Fact]
    public void Surah_pages_and_page_of_verse()
    {
        Assert.Equal([562, 563, 564], MushafPages.PagesForSurah(67));
        Assert.Equal(42, MushafPages.PageOf(VerseKey.Create(2, 255)));
        Assert.Throws<ArgumentOutOfRangeException>(() => MushafPages.GetPageRange(605));
    }
}

public class RevisionPageTests
{
    private static readonly DateOnly Today = new(2026, 12, 12);

    [Fact]
    public void Weak_comes_back_tomorrow()
    {
        var page = RevisionPage.Create(Guid.NewGuid(), 10, Today);
        page.Rate(RevisionRating.Strong, Today);
        page.Rate(RevisionRating.Weak, Today);
        Assert.Equal(1, page.IntervalDays);
        Assert.Equal(Today.AddDays(1), page.DueOn);
        Assert.Equal(2, page.TimesRevised);
    }

    [Fact]
    public void Strong_pages_get_longer_gaps_up_to_the_cap()
    {
        var page = RevisionPage.Create(Guid.NewGuid(), 10, Today);
        var gaps = new List<int>();
        for (var i = 0; i < 6; i++)
        {
            page.Rate(RevisionRating.Strong, Today);
            gaps.Add(page.IntervalDays);
        }
        Assert.Equal([4, 10, 25, 60, 60, 60], gaps);
    }

    [Fact]
    public void Okay_grows_slowly()
    {
        Assert.Equal(2, RevisionPage.NextInterval(0, RevisionRating.Okay));
        Assert.Equal(6, RevisionPage.NextInterval(4, RevisionRating.Okay));
    }

    [Fact]
    public void Profile_turns_minutes_into_pages()
    {
        var profile = HifzProfile.Create(Guid.NewGuid(), 5, DateTimeOffset.UtcNow);
        Assert.Equal(2, profile.PagesPerDay);
        profile.ChangeDailyMinutes(30, DateTimeOffset.UtcNow);
        Assert.Equal(15, profile.PagesPerDay);
        Assert.Throws<ArgumentOutOfRangeException>(() => profile.ChangeDailyMinutes(7, DateTimeOffset.UtcNow));
    }
}
