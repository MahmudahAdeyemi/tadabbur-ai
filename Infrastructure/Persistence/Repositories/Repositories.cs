using Application.Bookmarks;
using Application.Memorisation;
using Application.Reading;
using Application.Reflections;
using Application.Revision;
using Domain.Bookmarks;
using Domain.Memorisation;
using Domain.Reading;
using Domain.Reflections;
using Domain.Revision;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Repositories;

// Both repositories share the same AppDbContext for a request, so one SaveChanges
// stores everything changed in that request together (e.g. completing a session and
// saving its reflection).

public sealed class ReadingPlanRepository(AppDbContext db) : IReadingPlanRepository
{
    public Task<ReadingPlan?> GetForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        db.ReadingPlans.SingleOrDefaultAsync(p => p.UserId == userId, cancellationToken);

    public void Add(ReadingPlan plan) => db.ReadingPlans.Add(plan);

    public void Remove(ReadingPlan plan) => db.ReadingPlans.Remove(plan);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => db.SaveChangesAsync(cancellationToken);
}

public sealed class ReflectionRepository(AppDbContext db) : IReflectionRepository
{
    public async Task<IReadOnlyList<Reflection>> ListForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await db.Reflections
            .AsNoTracking()
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<Reflection?> GetAsync(Guid userId, Guid id, CancellationToken cancellationToken = default) =>
        db.Reflections.SingleOrDefaultAsync(r => r.UserId == userId && r.Id == id, cancellationToken);

    public void Add(Reflection reflection) => db.Reflections.Add(reflection);

    public void Remove(Reflection reflection) => db.Reflections.Remove(reflection);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => db.SaveChangesAsync(cancellationToken);
}

public sealed class MemorisationRepository(AppDbContext db) : IMemorisationRepository
{
    public async Task<IReadOnlyList<MemorisationEntry>> ListForSurahAsync(Guid userId, int surah, CancellationToken cancellationToken = default) =>
        await db.MemorisationEntries.AsNoTracking()
            .Where(e => e.UserId == userId && e.Surah == surah)
            .ToListAsync(cancellationToken);

    public Task<MemorisationEntry?> GetAsync(Guid userId, int surah, int verse, CancellationToken cancellationToken = default) =>
        db.MemorisationEntries.SingleOrDefaultAsync(e => e.UserId == userId && e.Surah == surah && e.Verse == verse, cancellationToken);

    public Task<MemorisationEntry?> GetLatestAsync(Guid userId, CancellationToken cancellationToken = default) =>
        db.MemorisationEntries.AsNoTracking()
            .Where(e => e.UserId == userId)
            .OrderByDescending(e => e.UpdatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<int> CountMemorisedAsync(Guid userId, CancellationToken cancellationToken = default) =>
        db.MemorisationEntries.CountAsync(e => e.UserId == userId && e.Status == MemorisationStatus.Memorised, cancellationToken);

    public void Add(MemorisationEntry entry) => db.MemorisationEntries.Add(entry);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => db.SaveChangesAsync(cancellationToken);
}

public sealed class RevisionRepository(AppDbContext db) : IRevisionRepository
{
    public Task<HifzProfile?> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default) =>
        db.HifzProfiles.SingleOrDefaultAsync(p => p.UserId == userId, cancellationToken);

    public void AddProfile(HifzProfile profile) => db.HifzProfiles.Add(profile);

    public async Task<IReadOnlyList<RevisionPage>> ListPagesAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await db.RevisionPages.Where(p => p.UserId == userId).OrderBy(p => p.Page).ToListAsync(cancellationToken);

    public Task<RevisionPage?> GetPageAsync(Guid userId, int page, CancellationToken cancellationToken = default) =>
        db.RevisionPages.SingleOrDefaultAsync(p => p.UserId == userId && p.Page == page, cancellationToken);

    public void AddPage(RevisionPage page) => db.RevisionPages.Add(page);

    public void RemovePage(RevisionPage page) => db.RevisionPages.Remove(page);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => db.SaveChangesAsync(cancellationToken);
}

public sealed class BookmarkRepository(AppDbContext db) : IBookmarkRepository
{
    public async Task<IReadOnlyList<Bookmark>> ListAsync(Guid userId, CancellationToken cancellationToken = default) =>
        await db.Bookmarks.AsNoTracking()
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<Bookmark?> GetAsync(Guid userId, int surah, int verse, CancellationToken cancellationToken = default) =>
        db.Bookmarks.SingleOrDefaultAsync(b => b.UserId == userId && b.Surah == surah && b.Verse == verse, cancellationToken);

    public void Add(Bookmark bookmark) => db.Bookmarks.Add(bookmark);

    public void Remove(Bookmark bookmark) => db.Bookmarks.Remove(bookmark);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) => db.SaveChangesAsync(cancellationToken);
}
