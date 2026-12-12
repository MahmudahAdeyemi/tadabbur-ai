namespace Domain.Revision;

/// <summary>How a hafiz/hafizah (or someone memorising) wants to revise: how much time they have each day.</summary>
public sealed class HifzProfile
{
    /// <summary>The time choices offered, in minutes per day.</summary>
    public static readonly IReadOnlyList<int> AllowedMinutes = [5, 10, 20, 30, 45, 60];

    /// <summary>About how long a page takes to revise from memory, in minutes.</summary>
    public const double MinutesPerPage = 2;

    public Guid UserId { get; private set; }
    public int DailyMinutes { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private HifzProfile() { } // for EF Core

    public static HifzProfile Create(Guid userId, int dailyMinutes, DateTimeOffset now)
    {
        if (userId == Guid.Empty) throw new ArgumentException("A profile needs a user.", nameof(userId));
        Validate(dailyMinutes);
        return new HifzProfile { UserId = userId, DailyMinutes = dailyMinutes, CreatedAt = now, UpdatedAt = now };
    }

    public void ChangeDailyMinutes(int dailyMinutes, DateTimeOffset now)
    {
        Validate(dailyMinutes);
        DailyMinutes = dailyMinutes;
        UpdatedAt = now;
    }

    /// <summary>Pages that fit in the daily time (at least one).</summary>
    public int PagesPerDay => Math.Max(1, (int)Math.Floor(DailyMinutes / MinutesPerPage));

    /// <summary>New verses to memorise per day for someone still memorising, scaled to their time.</summary>
    public int NewVersesPerDay => DailyMinutes switch
    {
        <= 5 => 2,
        <= 10 => 3,
        <= 20 => 5,
        <= 30 => 8,
        _ => 10,
    };

    private static void Validate(int dailyMinutes)
    {
        if (!AllowedMinutes.Contains(dailyMinutes))
            throw new ArgumentOutOfRangeException(nameof(dailyMinutes), $"Daily time must be one of {string.Join(", ", AllowedMinutes)} minutes.");
    }
}
