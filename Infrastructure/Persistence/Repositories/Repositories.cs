using Application.Reading;
using Application.Reflections;
using Domain.Reading;
using Domain.Reflections;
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
