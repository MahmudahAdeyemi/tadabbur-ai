using Domain.Quran;

namespace UnitTests.Domain;

public class QuranStructureTests
{
    [Fact]
    public void Verse_counts_add_up_to_6236()
    {
        var total = Enumerable.Range(1, SurahMetadata.SurahCount).Sum(SurahMetadata.GetVerseCount);
        Assert.Equal(SurahMetadata.TotalVerses, total);
    }

    [Fact]
    public void Every_verse_survives_a_round_trip_through_its_global_index()
    {
        for (var i = 0; i < SurahMetadata.TotalVerses; i++)
        {
            var key = VerseKey.FromGlobalIndex(i);
            Assert.Equal(i, key.GlobalIndex);
        }
    }

    [Theory]
    [InlineData(0, "1:1")]
    [InlineData(7, "2:1")]
    [InlineData(6235, "114:6")]
    public void Global_index_maps_to_the_right_verse(int index, string expected) =>
        Assert.Equal(expected, VerseKey.FromGlobalIndex(index).ToString());

    [Theory]
    [InlineData("2:286", true)]
    [InlineData("1:8", false)]
    [InlineData("115:1", false)]
    [InlineData("0:1", false)]
    [InlineData("abc", false)]
    [InlineData("", false)]
    public void VerseKey_rejects_verses_that_do_not_exist(string value, bool valid) =>
        Assert.Equal(valid, VerseKey.TryParse(value, out _));

    [Fact]
    public void Surah_names_are_available()
    {
        Assert.Equal("Al-Fatihah", SurahMetadata.GetName(1));
        Assert.Equal("Al-Mulk", SurahMetadata.GetName(67));
        Assert.Equal("An-Nas", SurahMetadata.GetName(114));
    }

    [Fact]
    public void A_range_can_cross_from_one_surah_into_the_next()
    {
        var range = VerseRange.FromGlobalIndex(5, 4); // 1:6, 1:7, 2:1, 2:2
        Assert.Equal("1:6", range.Start.ToString());
        Assert.Equal("2:2", range.End.ToString());
        Assert.Equal(4, range.Count);
        Assert.Equal(["1:6", "1:7", "2:1", "2:2"], range.Verses().Select(v => v.ToString()));
    }

    [Fact]
    public void A_range_stops_at_the_end_of_the_Quran()
    {
        var range = VerseRange.FromGlobalIndex(6230, 20);
        Assert.Equal("114:6", range.End.ToString());
        Assert.Equal(6, range.Count);
    }
}
