using Domain.Quran;

namespace Domain.Reflections;

/// <summary>A private note a user writes about a passage. Never sent to the AI.</summary>
public sealed class Reflection
{
    public const int MaxTextLength = 4000;
    public const int MaxPromptLength = 500;

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }

    /// <summary>First verse of the passage, e.g. "2:255".</summary>
    public string StartVerseKey { get; private set; } = string.Empty;

    /// <summary>Last verse of the passage, e.g. "2:260".</summary>
    public string EndVerseKey { get; private set; } = string.Empty;

    /// <summary>The reflection question the user answered, if any.</summary>
    public string? Prompt { get; private set; }

    public string Text { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }

    private Reflection() { } // for EF Core

    public static Reflection Create(Guid userId, VerseRange passage, string text, string? prompt)
    {
        if (userId == Guid.Empty) throw new ArgumentException("A reflection needs a user.", nameof(userId));

        var cleanText = (text ?? string.Empty).Trim();
        if (cleanText.Length == 0) throw new ArgumentException("A reflection can't be empty.", nameof(text));
        if (cleanText.Length > MaxTextLength)
            throw new ArgumentException($"A reflection can be at most {MaxTextLength} characters.", nameof(text));

        var cleanPrompt = string.IsNullOrWhiteSpace(prompt) ? null : prompt.Trim();
        if (cleanPrompt is { Length: > MaxPromptLength })
            throw new ArgumentException($"A prompt can be at most {MaxPromptLength} characters.", nameof(prompt));

        return new Reflection
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            StartVerseKey = passage.Start.ToString(),
            EndVerseKey = passage.End.ToString(),
            Prompt = cleanPrompt,
            Text = cleanText,
            CreatedAt = DateTimeOffset.UtcNow,
        };
    }
}
