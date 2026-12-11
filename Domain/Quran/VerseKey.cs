namespace Domain.Quran;

/// <summary>
/// A validated reference to a single verse, e.g. 2:286.
/// It is impossible to create a VerseKey that points to a verse that does not exist.
/// </summary>
public readonly record struct VerseKey
{
    public int Surah { get; }
    public int Verse { get; }

    private VerseKey(int surah, int verse)
    {
        Surah = surah;
        Verse = verse;
    }

    public static VerseKey Create(int surah, int verse)
    {
        if (!SurahMetadata.IsValidSurah(surah))
            throw new ArgumentOutOfRangeException(nameof(surah), $"Surah must be between 1 and {SurahMetadata.SurahCount}.");

        var max = SurahMetadata.GetVerseCount(surah);
        if (verse < 1 || verse > max)
            throw new ArgumentOutOfRangeException(nameof(verse), $"Surah {surah} has verses 1 to {max}.");

        return new VerseKey(surah, verse);
    }

    /// <summary>Parses "surah:verse" (e.g. "2:286"). Returns false for anything invalid.</summary>
    public static bool TryParse(string? value, out VerseKey key)
    {
        key = default;
        if (string.IsNullOrWhiteSpace(value)) return false;

        var parts = value.Trim().Split(':');
        if (parts.Length != 2) return false;
        if (!int.TryParse(parts[0], out var surah) || !int.TryParse(parts[1], out var verse)) return false;
        if (!SurahMetadata.IsValidSurah(surah)) return false;
        if (verse < 1 || verse > SurahMetadata.GetVerseCount(surah)) return false;

        key = new VerseKey(surah, verse);
        return true;
    }

    /// <summary>Position in the whole Quran (1:1 is 0).</summary>
    public int GlobalIndex => SurahMetadata.ToGlobalIndex(Surah, Verse);

    public static VerseKey FromGlobalIndex(int index)
    {
        var (surah, verse) = SurahMetadata.FromGlobalIndex(index);
        return new VerseKey(surah, verse);
    }

    public override string ToString() => $"{Surah}:{Verse}";
}