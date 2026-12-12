using Application.Revision;
using Domain.Revision;

namespace UnitTests.Fakes;

/// <summary>In-memory stand-in for the revision tables.</summary>
internal sealed class RevisionStore : IRevisionRepository
{
    public List<HifzProfile> Profiles { get; } = [];
    public List<RevisionPage> Pages { get; } = [];

    public Task<HifzProfile?> GetProfileAsync(Guid userId, CancellationToken ct = default) =>
        Task.FromResult(Profiles.SingleOrDefault(p => p.UserId == userId));
    public void AddProfile(HifzProfile profile) => Profiles.Add(profile);
    public Task<IReadOnlyList<RevisionPage>> ListPagesAsync(Guid userId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<RevisionPage>>(Pages.Where(p => p.UserId == userId).OrderBy(p => p.Page).ToList());
    public Task<RevisionPage?> GetPageAsync(Guid userId, int page, CancellationToken ct = default) =>
        Task.FromResult(Pages.SingleOrDefault(p => p.UserId == userId && p.Page == page));
    public void AddPage(RevisionPage page) => Pages.Add(page);
    public void RemovePage(RevisionPage page) => Pages.Remove(page);
    public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
}
