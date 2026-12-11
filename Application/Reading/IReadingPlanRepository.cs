using Domain.Reading;

namespace Application.Reading;

public interface IReadingPlanRepository
{
    Task<ReadingPlan?> GetForUserAsync(Guid userId, CancellationToken cancellationToken = default);
    void Add(ReadingPlan plan);
    void Remove(ReadingPlan plan);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
