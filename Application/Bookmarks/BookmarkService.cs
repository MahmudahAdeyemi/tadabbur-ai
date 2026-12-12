using Application.Common;
using Domain.Bookmarks;
using Domain.Quran;

namespace Application.Bookmarks;

public interface IBookmarkRepository
{
    Task<IReadOnlyList<Bookmark>> ListAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Bookmark?> GetAsync(Guid userId, int surah, int verse, CancellationToken cancellationToken = default);
    void Add(Bookmark bookmark);
    void Remove(Bookmark bookmark);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public sealed record AddBookmarkRequest(string VerseKey, string? Note);

public sealed record BookmarkDto(string VerseKey, int Surah, string SurahName, int Verse, int Page, string? Note, DateTimeOffset CreatedAt);

public interface IBookmarkService
{
    Task<IReadOnlyList<BookmarkDto>> ListAsync(CancellationToken cancellationToken = default);
    Task<BookmarkDto> AddAsync(AddBookmarkRequest request, CancellationToken cancellationToken = default);
    Task RemoveAsync(string verseKey, CancellationToken cancellationToken = default);
}

public sealed class BookmarkService(IBookmarkRepository bookmarks, ICurrentUser currentUser, IClock clock) : IBookmarkService
{
    /// <summary>Most bookmarks one user can keep.</summary>
    public const int MaxBookmarks = 500;

    public async Task<IReadOnlyList<BookmarkDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var userId = currentUser.RequireUserId();
        return (await bookmarks.ListAsync(userId, cancellationToken)).Select(ToDto).ToList();
    }

    public async Task<BookmarkDto> AddAsync(AddBookmarkRequest request, CancellationToken cancellationToken = default)
    {
        if (!VerseKey.TryParse(request.VerseKey, out var key)) throw new ValidationException($"'{request.VerseKey}' is not a valid verse.");
        if (request.Note is { Length: > Bookmark.MaxNoteLength }) throw new ValidationException($"A note can be at most {Bookmark.MaxNoteLength} characters.");

        var userId = currentUser.RequireUserId();
        var existing = await bookmarks.GetAsync(userId, key.Surah, key.Verse, cancellationToken);
        if (existing is not null) return ToDto(existing); // adding twice is harmless

        if ((await bookmarks.ListAsync(userId, cancellationToken)).Count >= MaxBookmarks)
            throw new ValidationException($"You can keep up to {MaxBookmarks} bookmarks. Remove some first.");

        var bookmark = Bookmark.Create(userId, key, request.Note, clock.UtcNow);
        bookmarks.Add(bookmark);
        await bookmarks.SaveChangesAsync(cancellationToken);
        return ToDto(bookmark);
    }

    public async Task RemoveAsync(string verseKey, CancellationToken cancellationToken = default)
    {
        if (!VerseKey.TryParse(verseKey, out var key)) throw new ValidationException($"'{verseKey}' is not a valid verse.");

        var userId = currentUser.RequireUserId();
        var existing = await bookmarks.GetAsync(userId, key.Surah, key.Verse, cancellationToken);
        if (existing is null) return;
        bookmarks.Remove(existing);
        await bookmarks.SaveChangesAsync(cancellationToken);
    }

    private static BookmarkDto ToDto(Bookmark b) =>
        new(b.Key.ToString(), b.Surah, SurahMetadata.GetName(b.Surah), b.Verse, MushafPages.PageOf(b.Key), b.Note, b.CreatedAt);
}
