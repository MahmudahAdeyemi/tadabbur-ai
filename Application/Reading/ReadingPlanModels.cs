using Domain.Reading;

namespace Application.Reading;

public sealed record CreatePlanRequest(ReadingGoal Goal, DailyTime DailyTime);

/// <summary>A passage of the plan, e.g. "Al-Baqarah 2:255–2:260".</summary>
public sealed record PortionDto(
    string StartVerseKey,
    string EndVerseKey,
    string Label,
    int VerseCount,
    int EstimatedMinutes);

public sealed record PlanDto(
    ReadingGoal Goal,
    DailyTime DailyTime,
    int VersesPerDay,
    int SessionsCompleted,
    int VersesRead,
    int TotalVerses,
    int PercentComplete,
    DateOnly StartedOn,
    DateOnly ProjectedFinishDate,
    int MissedDays,
    bool CompletedToday,
    bool IsFinished,
    PortionDto? CurrentPortion);

/// <summary>Today's session: the plan summary plus the verses to read.</summary>
public sealed record TodaySessionDto(PlanDto Plan, IReadOnlyList<Quran.PassageVerseDto> Verses);

public sealed record CompleteSessionRequest(ReflectionInput? Reflection);

public sealed record ReflectionInput(string Text, string? Prompt);

public sealed record CompleteSessionResult(PlanDto Plan, PortionDto CompletedPortion, bool ReflectionSaved);
