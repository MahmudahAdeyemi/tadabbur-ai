using Domain.Quran;

namespace Domain.Revision;

/// <summary>How well a page was recited from memory in a revision.</summary>
public enum RevisionRating
{
    /// <summary>Many mistakes or needed to look: comes back tomorrow.</summary>
    Weak = 1,

    /// <summary>A few hesitations.</summary>
    Okay = 2,

    /// <summary>Smooth, no mistakes.</summary>
    Strong = 3,
}

/// <summary>
/// One memorised page in a user's revision (muraja'ah) cycle, scheduled by spaced repetition:
/// the better a page is known, the longer until it comes back. Weak pages return the next day.
/// </summary>
public sealed class RevisionPage
{
    /// <summary>Longest gap between revisions of a page, so nothing is left too long.</summary>
    public const int MaxIntervalDays = 60;

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public int Page { get; private set; }
    public DateOnly DueOn { get; private set; }
    public int IntervalDays { get; private set; }
    public RevisionRating? LastRating { get; private set; }
    public DateOnly? LastRevisedOn { get; private set; }
    public int TimesRevised { get; private set; }

    private RevisionPage() { } // for EF Core

    public static RevisionPage Create(Guid userId, int page, DateOnly firstDueOn)
    {
        if (userId == Guid.Empty) throw new ArgumentException("A page needs a user.", nameof(userId));
        if (!MushafPages.IsValidPage(page)) throw new ArgumentOutOfRangeException(nameof(page));

        return new RevisionPage
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Page = page,
            DueOn = firstDueOn,
            IntervalDays = 0,
        };
    }

    public bool IsDue(DateOnly today) => DueOn <= today;

    public int DaysOverdue(DateOnly today) => Math.Max(0, today.DayNumber - DueOn.DayNumber);

    /// <summary>Records a revision and schedules the next one.</summary>
    public void Rate(RevisionRating rating, DateOnly today)
    {
        if (!Enum.IsDefined(rating)) throw new ArgumentOutOfRangeException(nameof(rating));

        IntervalDays = NextInterval(IntervalDays, rating);
        DueOn = today.AddDays(IntervalDays);
        LastRating = rating;
        LastRevisedOn = today;
        TimesRevised++;
    }

    /// <summary>Weak → 1 day; Okay → about 1.5× longer (at least 2); Strong → about 2.5× longer (at least 4). Capped at 60 days.</summary>
    public static int NextInterval(int current, RevisionRating rating)
    {
        var next = rating switch
        {
            RevisionRating.Weak => 1,
            RevisionRating.Okay => Math.Max(2, (int)Math.Round(current * 1.5)),
            RevisionRating.Strong => Math.Max(4, (int)Math.Round(current * 2.5)),
            _ => throw new ArgumentOutOfRangeException(nameof(rating)),
        };
        return Math.Min(next, MaxIntervalDays);
    }
}
