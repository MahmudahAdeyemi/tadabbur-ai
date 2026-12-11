using Domain.Quran;

namespace Domain.Memorisation;

public enum MemorisationStatus
{
    /// <summary>The user is still practising this verse.</summary>
    NeedsPractice = 1,

    /// <summary>The user has marked this verse as memorised.</summary>
    Memorised = 2,
}

/// <summary>Where a user stands with one verse they are memorising.</summary>
public sealed class MemorisationEntry
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public int Surah { get; private set; }
    public int Verse { get; private set; }
    public MemorisationStatus Status { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private MemorisationEntry() { } // for EF Core

    public static MemorisationEntry Create(Guid userId, VerseKey verse, MemorisationStatus status, DateTimeOffset now)
    {
        if (userId == Guid.Empty) throw new ArgumentException("An entry needs a user.", nameof(userId));
        if (!Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(status));

        return new MemorisationEntry
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Surah = verse.Surah,
            Verse = verse.Verse,
            Status = status,
            UpdatedAt = now,
        };
    }

    public VerseKey Key => VerseKey.Create(Surah, Verse);

    public void SetStatus(MemorisationStatus status, DateTimeOffset now)
    {
        if (!Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(status));
        Status = status;
        UpdatedAt = now;
    }
}
