using Domain.Quran;
using Domain.Reading;
using Domain.Reflections;

namespace UnitTests.Domain;

public class ReadingPlanTests
{
    private static readonly Guid User = Guid.NewGuid();
    private static readonly DateOnly Day1 = new(2026, 12, 11);

    [Fact]
    public void New_plan_starts_at_the_first_verse()
    {
        var plan = ReadingPlan.Create(User, ReadingGoal.BuildHabit, DailyTime.Short, Day1);

        Assert.Equal(5, plan.VersesPerDay);
        // Al-Fatihah (7 verses) is kept whole rather than split 5 + 2.
        Assert.Equal("1:1", plan.CurrentPortion()!.Value.Start.ToString());
        Assert.Equal("1:7", plan.CurrentPortion()!.Value.End.ToString());
        Assert.Equal(0, plan.MissedDays(Day1));
        Assert.False(plan.HasCompletedToday(Day1));
    }

    [Fact]
    public void Completing_a_session_moves_to_the_next_portion()
    {
        var plan = ReadingPlan.Create(User, ReadingGoal.BuildHabit, DailyTime.Short, Day1);

        var done = plan.CompleteSession(Day1);

        Assert.Equal("1:1-1:7", done.ToString());
        Assert.Equal(1, plan.SessionsCompleted);
        Assert.Equal(7, plan.VersesRead);
        Assert.True(plan.HasCompletedToday(Day1));
        // Al-Baqarah is long, so it is split into daily portions of 5.
        Assert.Equal("2:1", plan.CurrentPortion()!.Value.Start.ToString());
        Assert.Equal("2:5", plan.CurrentPortion()!.Value.End.ToString());
    }

    [Fact]
    public void Missing_days_never_loses_progress_it_only_moves_the_finish_date()
    {
        var plan = ReadingPlan.Create(User, ReadingGoal.CompleteQuran, DailyTime.Long, Day1); // 70 verses/day
        plan.CompleteSession(Day1);
        var finishIfOnTrack = plan.ProjectedFinishDate(Day1.AddDays(1));

        var fourDaysLater = Day1.AddDays(4);

        Assert.Equal(3, plan.MissedDays(fourDaysLater));
        Assert.Equal(7, plan.VersesRead); // Al-Fatihah done, nothing lost
        Assert.Equal(finishIfOnTrack.AddDays(3), plan.ProjectedFinishDate(fourDaysLater));
    }

    [Fact]
    public void Missed_days_count_from_the_start_when_nothing_has_been_read()
    {
        var plan = ReadingPlan.Create(User, ReadingGoal.Understand, DailyTime.Short, Day1);
        Assert.Equal(0, plan.MissedDays(Day1));
        Assert.Equal(2, plan.MissedDays(Day1.AddDays(2)));
    }

    [Fact]
    public void Projected_finish_date_matches_the_number_of_remaining_sessions()
    {
        var plan = ReadingPlan.Create(User, ReadingGoal.CompleteQuran, DailyTime.Long, Day1); // 70/day
        var sessions = (SurahMetadata.TotalVerses + 69) / 70; // 90
        Assert.Equal(Day1.AddDays(sessions - 1), plan.ProjectedFinishDate(Day1));
    }

    [Fact]
    public void Short_surahs_are_grouped_and_never_split()
    {
        // Start at Al-Kawthar (108): 108 (3) + 109 (6) + 110 (3) + 111 (5) = 17 verses, within 15 + 50%.
        var plan = ReadingPlan.Create(User, ReadingGoal.BuildHabit, DailyTime.Long, Day1); // 15/day
        var day = Day1;
        while (plan.CurrentPortion()!.Value.Start.Surah < 108) plan.CompleteSession(day = day.AddDays(1));

        var portion = plan.CurrentPortion()!.Value;
        Assert.Equal("108:1", portion.Start.ToString());
        Assert.Equal("111:5", portion.End.ToString());
    }

    [Fact]
    public void Every_portion_ends_at_a_surah_end_unless_the_surah_is_too_long()
    {
        foreach (var (goal, time) in new[] { (ReadingGoal.Understand, DailyTime.Short), (ReadingGoal.BuildHabit, DailyTime.Medium), (ReadingGoal.CompleteQuran, DailyTime.Long) })
        {
            var plan = ReadingPlan.Create(User, goal, time, Day1);
            var max = plan.VersesPerDay + plan.VersesPerDay / 2;
            var day = Day1;
            while (!plan.IsFinished)
            {
                var portion = plan.CurrentPortion()!.Value;
                Assert.InRange(portion.Count, 1, max);
                plan.CompleteSession(day = day.AddDays(1));
            }
            Assert.Equal(SurahMetadata.TotalVerses, plan.VersesRead);
        }
    }

    [Fact]
    public void Plan_finishes_exactly_at_the_end_of_the_Quran()
    {
        var plan = ReadingPlan.Create(User, ReadingGoal.CompleteQuran, DailyTime.Long, Day1);
        var day = Day1;
        while (!plan.IsFinished) plan.CompleteSession(day = day.AddDays(1));

        Assert.Equal(SurahMetadata.TotalVerses, plan.VersesRead);
        Assert.Null(plan.CurrentPortion());
        Assert.Throws<InvalidOperationException>(() => plan.CompleteSession(day.AddDays(1)));
    }

    [Fact]
    public void Reflection_must_not_be_empty_or_too_long()
    {
        var passage = VerseRange.FromGlobalIndex(0, 7);
        Assert.Throws<ArgumentException>(() => Reflection.Create(User, passage, "   ", null));
        Assert.Throws<ArgumentException>(() => Reflection.Create(User, passage, new string('a', Reflection.MaxTextLength + 1), null));

        var ok = Reflection.Create(User, passage, "  This reminded me to be grateful.  ", "What stood out?");
        Assert.Equal("This reminded me to be grateful.", ok.Text);
        Assert.Equal("1:1", ok.StartVerseKey);
        Assert.Equal("1:7", ok.EndVerseKey);
    }
}
