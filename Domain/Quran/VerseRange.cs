namespace Domain.Quran;

/// <summary>A continuous run of verses, e.g. 2:255–2:260. May cross from one surah into the next.</summary>
public readonly record struct VerseRange
{
    public VerseKey Start { get; }
    public VerseKey End { get; }

    private VerseRange(VerseKey start, VerseKey end)
    {
        Start = start;
        End = end;
    }

    public static VerseRange Create(VerseKey start, VerseKey end)
    {
        if (end.GlobalIndex < start.GlobalIndex)
            throw new ArgumentException($"Range end {end} comes before start {start}.", nameof(end));

        return new VerseRange(start, end);
    }

    /// <summary>The range starting at a whole-Quran position and covering <paramref name="count"/> verses (cut at the end of the Quran).</summary>
    public static VerseRange FromGlobalIndex(int startIndex, int count)
    {
        if (count < 1) throw new ArgumentOutOfRangeException(nameof(count), "A range needs at least one verse.");

        var lastIndex = Math.Min(startIndex + count, SurahMetadata.TotalVerses) - 1;
        return new VerseRange(VerseKey.FromGlobalIndex(startIndex), VerseKey.FromGlobalIndex(lastIndex));
    }

    public int Count => End.GlobalIndex - Start.GlobalIndex + 1;

    /// <summary>Every verse in the range, in order.</summary>
    public IEnumerable<VerseKey> Verses()
    {
        for (var i = Start.GlobalIndex; i <= End.GlobalIndex; i++)
            yield return VerseKey.FromGlobalIndex(i);
    }

    public override string ToString() => Count == 1 ? Start.ToString() : $"{Start}-{End}";
}
