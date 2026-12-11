using Domain.Quran;

namespace Domain.Reading;

/// <summary>
/// A user's personal reading plan. It moves forward only when a session is completed,
/// so missing a day never "loses" anything: the plan simply continues from where the
/// user stopped and the finish date moves.
/// </summary>
public sealed class ReadingPlan
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public ReadingGoal Goal { get; private set; }
    public DailyTime DailyTime { get; private set; }

    /// <summary>How many verses make up one daily session.</summary>
    public int VersesPerDay { get; private set; }

    /// <summary>Whole-Quran position of the next verse to read (0 = 1:1).</summary>
    public int NextVerseIndex { get; private set; }

    public int SessionsCompleted { get; private set; }
    public DateOnly StartedOn { get; private set; }
    public DateOnly? LastCompletedOn { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private ReadingPlan() { } // for EF Core

    public static ReadingPlan Create(Guid userId, ReadingGoal goal, DailyTime dailyTime, DateOnly today)
    {
        if (userId == Guid.Empty) throw new ArgumentException("A plan needs a user.", nameof(userId));
        if (!Enum.IsDefined(goal)) throw new ArgumentOutOfRangeException(nameof(goal));
        if (!Enum.IsDefined(dailyTime)) throw new ArgumentOutOfRangeException(nameof(dailyTime));

        return new ReadingPlan
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Goal = goal,
            DailyTime = dailyTime,
            VersesPerDay = VersesPerDayFor(goal, dailyTime),
            NextVerseIndex = 0,
            SessionsCompleted = 0,
            StartedOn = today,
            CreatedAt = DateTimeOffset.UtcNow,
        };
    }

    /// <summary>
    /// Daily portion size. Finishing the Quran needs bigger portions; understanding needs
    /// small ones, because each verse is read with its explanation.
    /// </summary>
    public static int VersesPerDayFor(ReadingGoal goal, DailyTime dailyTime) => (goal, dailyTime) switch
    {
        (ReadingGoal.CompleteQuran, DailyTime.Short) => 20,
        (ReadingGoal.CompleteQuran, DailyTime.Medium) => 40,
        (ReadingGoal.CompleteQuran, DailyTime.Long) => 70,
        (ReadingGoal.Understand, DailyTime.Short) => 3,
        (ReadingGoal.Understand, DailyTime.Medium) => 6,
        (ReadingGoal.Understand, DailyTime.Long) => 10,
        (ReadingGoal.BuildHabit, DailyTime.Short) => 5,
        (ReadingGoal.BuildHabit, DailyTime.Medium) => 10,
        (ReadingGoal.BuildHabit, DailyTime.Long) => 15,
        _ => throw new ArgumentOutOfRangeException(nameof(goal)),
    };

    public bool IsFinished => NextVerseIndex >= SurahMetadata.TotalVerses;

    public int VersesRead => NextVerseIndex;

    public int RemainingVerses => SurahMetadata.TotalVerses - NextVerseIndex;

    public int RemainingSessions => (RemainingVerses + VersesPerDay - 1) / VersesPerDay;

    /// <summary>
    /// The verses for the next session, or null once the whole Quran has been read.
    /// Portions follow surah boundaries where they can: a surah that ends within (or just past)
    /// the day's size is finished in the same session, short surahs are grouped together,
    /// and only long surahs are split.
    /// </summary>
    public VerseRange? CurrentPortion()
    {
        if (IsFinished) return null;

        var target = VersesPerDay;
        var max = VersesPerDay + VersesPerDay / 2; // allow up to 50% more to finish a surah
        var position = NextVerseIndex;
        var taken = 0;

        while (position < SurahMetadata.TotalVerses && taken < target)
        {
            var (surah, verse) = SurahMetadata.FromGlobalIndex(position);
            var restOfSurah = SurahMetadata.GetVerseCount(surah) - verse + 1;

            if (taken + restOfSurah <= max)
            {
                // The rest of this surah fits: take all of it, then maybe the next surah too.
                taken += restOfSurah;
                position += restOfSurah;
            }
            else
            {
                // Doesn't fit. Split it only if nothing has been taken yet today.
                if (taken == 0) taken = target;
                break;
            }
        }

        return VerseRange.FromGlobalIndex(NextVerseIndex, taken);
    }

    public bool HasCompletedToday(DateOnly today) => LastCompletedOn == today;

    /// <summary>
    /// Full days with no session since the last one (or since starting). Used only to show
    /// a gentle "no problem" message, never to penalise.
    /// </summary>
    public int MissedDays(DateOnly today)
    {
        var reference = LastCompletedOn ?? StartedOn.AddDays(-1);
        return Math.Max(0, today.DayNumber - reference.DayNumber - 1);
    }

    /// <summary>When the plan will finish if the user reads one session a day from now on.</summary>
    public DateOnly ProjectedFinishDate(DateOnly today)
    {
        if (IsFinished) return LastCompletedOn ?? today;

        // If today's session is done, the next one is tomorrow.
        var firstRemainingDay = HasCompletedToday(today) ? today.AddDays(1) : today;
        return firstRemainingDay.AddDays(RemainingSessions - 1);
    }

    /// <summary>Marks the current portion as read and moves the plan forward.</summary>
    public VerseRange CompleteSession(DateOnly today)
    {
        var portion = CurrentPortion()
                      ?? throw new InvalidOperationException("The whole Quran has already been read in this plan.");

        NextVerseIndex += portion.Count;
        SessionsCompleted++;
        LastCompletedOn = today;
        return portion;
    }
}
