namespace Domain.Quran;

/// <summary>
/// Fixed structural facts about the Quran (Hafs, 6,236 verses).
/// Used to validate every verse reference before it reaches an external API.
/// </summary>
public static class SurahMetadata
{
    public const int SurahCount = 114;
    public const int TotalVerses = 6236;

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

    // Transliterated surah names, index 0 = Surah 1.
    private static readonly string[] Names =
    [
        "Al-Fatihah", "Al-Baqarah", "Ali 'Imran", "An-Nisa", "Al-Ma'idah", "Al-An'am",
        "Al-A'raf", "Al-Anfal", "At-Tawbah", "Yunus", "Hud", "Yusuf",
        "Ar-Ra'd", "Ibrahim", "Al-Hijr", "An-Nahl", "Al-Isra", "Al-Kahf",
        "Maryam", "Ta-Ha", "Al-Anbiya", "Al-Hajj", "Al-Mu'minun", "An-Nur",
        "Al-Furqan", "Ash-Shu'ara", "An-Naml", "Al-Qasas", "Al-'Ankabut", "Ar-Rum",
        "Luqman", "As-Sajdah", "Al-Ahzab", "Saba", "Fatir", "Ya-Sin",
        "As-Saffat", "Sad", "Az-Zumar", "Ghafir", "Fussilat", "Ash-Shura",
        "Az-Zukhruf", "Ad-Dukhan", "Al-Jathiyah", "Al-Ahqaf", "Muhammad", "Al-Fath",
        "Al-Hujurat", "Qaf", "Adh-Dhariyat", "At-Tur", "An-Najm", "Al-Qamar",
        "Ar-Rahman", "Al-Waqi'ah", "Al-Hadid", "Al-Mujadilah", "Al-Hashr", "Al-Mumtahanah",
        "As-Saff", "Al-Jumu'ah", "Al-Munafiqun", "At-Taghabun", "At-Talaq", "At-Tahrim",
        "Al-Mulk", "Al-Qalam", "Al-Haqqah", "Al-Ma'arij", "Nuh", "Al-Jinn",
        "Al-Muzzammil", "Al-Muddaththir", "Al-Qiyamah", "Al-Insan", "Al-Mursalat", "An-Naba",
        "An-Nazi'at", "'Abasa", "At-Takwir", "Al-Infitar", "Al-Mutaffifin", "Al-Inshiqaq",
        "Al-Buruj", "At-Tariq", "Al-A'la", "Al-Ghashiyah", "Al-Fajr", "Al-Balad",
        "Ash-Shams", "Al-Layl", "Ad-Duha", "Ash-Sharh", "At-Tin", "Al-'Alaq",
        "Al-Qadr", "Al-Bayyinah", "Az-Zalzalah", "Al-'Adiyat", "Al-Qari'ah", "At-Takathur",
        "Al-'Asr", "Al-Humazah", "Al-Fil", "Quraysh", "Al-Ma'un", "Al-Kawthar",
        "Al-Kafirun", "An-Nasr", "Al-Masad", "Al-Ikhlas", "Al-Falaq", "An-Nas"
    ];

    // Index of the first verse of each surah in the whole Quran (0-based), built once.
    private static readonly int[] FirstVerseIndex = BuildFirstVerseIndex();

    private static int[] BuildFirstVerseIndex()
    {
        var starts = new int[SurahCount];
        for (var i = 1; i < SurahCount; i++) starts[i] = starts[i - 1] + VerseCounts[i - 1];
        return starts;
    }

    public static string GetName(int surah)
    {
        if (!IsValidSurah(surah))
            throw new ArgumentOutOfRangeException(nameof(surah), $"Surah must be between 1 and {SurahCount}.");

        return Names[surah - 1];
    }

    /// <summary>Position of a verse in the whole Quran: 1:1 is 0, 114:6 is 6235.</summary>
    public static int ToGlobalIndex(int surah, int verse) => FirstVerseIndex[surah - 1] + verse - 1;

    /// <summary>The surah and verse at a position in the whole Quran (0 to 6235).</summary>
    public static (int Surah, int Verse) FromGlobalIndex(int index)
    {
        if (index is < 0 or >= TotalVerses)
            throw new ArgumentOutOfRangeException(nameof(index), $"Index must be between 0 and {TotalVerses - 1}.");

        var surah = Array.BinarySearch(FirstVerseIndex, index);
        if (surah < 0) surah = ~surah - 1; // the surah whose first verse is just before the index
        return (surah + 1, index - FirstVerseIndex[surah] + 1);
    }

    public static bool IsValidSurah(int surah) => surah is >= 1 and <= SurahCount;

    public static int GetVerseCount(int surah)
    {
        if (!IsValidSurah(surah))
            throw new ArgumentOutOfRangeException(nameof(surah), $"Surah must be between 1 and {SurahCount}.");

        return VerseCounts[surah - 1];
    }
}