namespace Domain.Quran;

/// <summary>
/// Fixed structural facts about the Quran (Hafs, 6,236 verses).
/// Used to validate every verse reference before it reaches an external API.
/// </summary>
public static class SurahMetadata
{
    public const int SurahCount = 114;

    // Index 0 = Surah 1 (Al-Fatihah) ... index 113 = Surah 114 (An-Nas)
    private static readonly int[] VerseCounts =
    [
        7, 286, 200, 176, 120, 165, 206, 75, 129, 109,
        123, 111, 43, 52, 99, 128, 111, 110, 98, 135,
        112, 78, 118, 64, 77, 227, 93, 88, 69, 60,
        34, 30, 73, 54, 45, 83, 182, 88, 75, 85,
        54, 53, 89, 59, 37, 35, 38, 29, 18, 45,
        60, 49, 62, 55, 78, 96, 29, 22, 24, 13,
        14, 11, 11, 18, 12, 12, 30, 52, 52, 44,
        28, 28, 20, 56, 40, 31, 50, 40, 46, 42,
        29, 19, 36, 25, 22, 17, 19, 26, 30, 20,
        15, 21, 11, 8, 8, 19, 5, 8, 8, 11,
        11, 8, 3, 9, 5, 4, 7, 3, 6, 3,
        5, 4, 5, 6
    ];

    public static bool IsValidSurah(int surah) => surah is >= 1 and <= SurahCount;

    public static int GetVerseCount(int surah)
    {
        if (!IsValidSurah(surah))
            throw new ArgumentOutOfRangeException(nameof(surah), $"Surah must be between 1 and {SurahCount}.");

        return VerseCounts[surah - 1];
    }
}