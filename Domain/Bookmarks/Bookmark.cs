using Domain.Quran;

namespace Domain.Bookmarks;

/// <summary>A verse the user saved to come back to.</summary>
public sealed class Bookmark
{
    public const int MaxNoteLength = 300;

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public int Surah { get; private set; }
    public int Verse { get; private set; }
    public string? Note { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private Bookmark() { } // for EF Core

    public static Bookmark Create(Guid userId, VerseKey verse, string? note, DateTimeOffset now)
    {
        if (userId == Guid.Empty) throw new ArgumentException("A bookmark needs a user.", nameof(userId));
        note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (note is { Length: > MaxNoteLength })
            throw new ArgumentException($"A note can be at most {MaxNoteLength} characters.", nameof(note));

        return new Bookmark { Id = Guid.NewGuid(), UserId = userId, Surah = verse.Surah, Verse = verse.Verse, Note = note, CreatedAt = now };
    }

    public VerseKey Key => VerseKey.Create(Surah, Verse);
}
