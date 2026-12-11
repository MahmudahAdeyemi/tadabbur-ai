namespace Domain.Reading;

/// <summary>What the user wants from their reading (onboarding question 1).</summary>
public enum ReadingGoal
{
    /// <summary>Read the whole Quran from start to finish.</summary>
    CompleteQuran = 1,

    /// <summary>Read less, but understand each verse well.</summary>
    Understand = 2,

    /// <summary>Build a steady daily habit.</summary>
    BuildHabit = 3,
}

/// <summary>How much time the user has each day (onboarding question 2).</summary>
public enum DailyTime
{
    /// <summary>5–10 minutes</summary>
    Short = 1,

    /// <summary>15–20 minutes</summary>
    Medium = 2,

    /// <summary>30+ minutes</summary>
    Long = 3,
}
