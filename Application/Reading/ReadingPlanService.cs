using Application.Common;
using Application.Quran;
using Application.Reflections;
using Domain.Quran;
using Domain.Reading;
using Domain.Reflections;

namespace Application.Reading;

public interface IReadingPlanService
{
    /// <summary>The signed-in user's plan, or null if they haven't done onboarding yet.</summary>
    Task<PlanDto?> GetMyPlanAsync(CancellationToken cancellationToken = default);

    /// <summary>Creates the plan from the onboarding answers (replaces any existing plan).</summary>
    Task<PlanDto> CreatePlanAsync(CreatePlanRequest request, CancellationToken cancellationToken = default);

    /// <summary>The plan plus the verses of the current portion.</summary>
    Task<TodaySessionDto> GetTodayAsync(CancellationToken cancellationToken = default);

    /// <summary>Marks the current portion as read, optionally saving a reflection with it.</summary>
    Task<CompleteSessionResult> CompleteTodayAsync(CompleteSessionRequest request, CancellationToken cancellationToken = default);
}

public sealed class ReadingPlanService(
    IReadingPlanRepository plans,
    IReflectionRepository reflections,
    IVerseStudyService verseStudy,
    ICurrentUser currentUser,
    IClock clock) : IReadingPlanService
{
    // A rough reading pace used only for the "about N min" hint.
    private const double MinutesPerVerse = 0.5;

    public async Task<PlanDto?> GetMyPlanAsync(CancellationToken cancellationToken = default)
    {
        var plan = await plans.GetForUserAsync(currentUser.RequireUserId(), cancellationToken);
        return plan is null ? null : ToDto(plan, clock.Today);
    }

    public async Task<PlanDto> CreatePlanAsync(CreatePlanRequest request, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(request.Goal)) throw new ValidationException("Please choose a goal.");
        if (!Enum.IsDefined(request.DailyTime)) throw new ValidationException("Please choose how much time you have.");

        var userId = currentUser.RequireUserId();
        var existing = await plans.GetForUserAsync(userId, cancellationToken);
        if (existing is not null) plans.Remove(existing);

        var plan = ReadingPlan.Create(userId, request.Goal, request.DailyTime, clock.Today);
        plans.Add(plan);
        await plans.SaveChangesAsync(cancellationToken);

        return ToDto(plan, clock.Today);
    }

    public async Task<TodaySessionDto> GetTodayAsync(CancellationToken cancellationToken = default)
    {
        var plan = await RequirePlanAsync(cancellationToken);
        var portion = plan.CurrentPortion();

        var verses = portion is null
            ? []
            : await verseStudy.GetPassageAsync(portion.Value, cancellationToken);

        return new TodaySessionDto(ToDto(plan, clock.Today), verses);
    }

    public async Task<CompleteSessionResult> CompleteTodayAsync(CompleteSessionRequest request, CancellationToken cancellationToken = default)
    {
        var plan = await RequirePlanAsync(cancellationToken);
        if (plan.IsFinished) throw new ValidationException("You've already read the whole Quran in this plan. Alhamdulillah!");

        var completed = plan.CompleteSession(clock.Today);

        var reflectionSaved = false;
        if (!string.IsNullOrWhiteSpace(request.Reflection?.Text))
        {
            reflections.Add(CreateReflection(plan.UserId, completed, request.Reflection));
            reflectionSaved = true;
        }

        // One save: the plan moves forward and the reflection is stored together, or neither is.
        await plans.SaveChangesAsync(cancellationToken);

        return new CompleteSessionResult(ToDto(plan, clock.Today), ToPortionDto(completed), reflectionSaved);
    }

    private async Task<ReadingPlan> RequirePlanAsync(CancellationToken cancellationToken) =>
        await plans.GetForUserAsync(currentUser.RequireUserId(), cancellationToken)
        ?? throw new NotFoundException("You don't have a reading plan yet.");

    private static Reflection CreateReflection(Guid userId, VerseRange passage, ReflectionInput input)
    {
        try
        {
            return Reflection.Create(userId, passage, input.Text, input.Prompt);
        }
        catch (ArgumentException ex)
        {
            throw new ValidationException(ex.Message);
        }
    }

    internal static PlanDto ToDto(ReadingPlan plan, DateOnly today)
    {
        var portion = plan.CurrentPortion();
        return new PlanDto(
            plan.Goal,
            plan.DailyTime,
            plan.VersesPerDay,
            plan.SessionsCompleted,
            plan.VersesRead,
            SurahMetadata.TotalVerses,
            (int)Math.Floor(plan.VersesRead * 100.0 / SurahMetadata.TotalVerses),
            plan.StartedOn,
            plan.ProjectedFinishDate(today),
            plan.MissedDays(today),
            plan.HasCompletedToday(today),
            plan.IsFinished,
            portion is null ? null : ToPortionDto(portion.Value));
    }

    internal static PortionDto ToPortionDto(VerseRange range) => new(
        range.Start.ToString(),
        range.End.ToString(),
        Label(range),
        range.Count,
        Math.Max(1, (int)Math.Ceiling(range.Count * MinutesPerVerse)));

    /// <summary>"Al-Baqarah 2:255–260" or "Al-Fatihah 1:1–Al-Baqarah 2:13".</summary>
    internal static string Label(VerseRange range)
    {
        var startName = SurahMetadata.GetName(range.Start.Surah);
        if (range.Count == 1) return $"{startName} {range.Start}";
        if (range.Start.Surah == range.End.Surah)
            return $"{startName} {range.Start}–{range.End.Verse}";

        return $"{startName} {range.Start} – {SurahMetadata.GetName(range.End.Surah)} {range.End}";
    }
}
