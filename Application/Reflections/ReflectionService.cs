using Application.Common;
using Application.Reading;
using Domain.Quran;
using Domain.Reflections;

namespace Application.Reflections;

public interface IReflectionRepository
{
    Task<IReadOnlyList<Reflection>> ListForUserAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<Reflection?> GetAsync(Guid userId, Guid id, CancellationToken cancellationToken = default);
    void Add(Reflection reflection);
    void Remove(Reflection reflection);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public sealed record ReflectionDto(
    Guid Id,
    string StartVerseKey,
    string EndVerseKey,
    string PassageLabel,
    string? Prompt,
    string Text,
    DateTimeOffset CreatedAt);

public sealed record CreateReflectionRequest(string StartVerseKey, string EndVerseKey, string Text, string? Prompt);

public interface IReflectionService
{
    Task<IReadOnlyList<ReflectionDto>> ListMineAsync(CancellationToken cancellationToken = default);
    Task<ReflectionDto> CreateAsync(CreateReflectionRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

/// <summary>A user's private journal. Every query is limited to the signed-in user.</summary>
public sealed class ReflectionService(IReflectionRepository reflections, ICurrentUser currentUser) : IReflectionService
{
    public async Task<IReadOnlyList<ReflectionDto>> ListMineAsync(CancellationToken cancellationToken = default)
    {
        var items = await reflections.ListForUserAsync(currentUser.RequireUserId(), cancellationToken);
        return items.Select(ToDto).ToList();
    }

    public async Task<ReflectionDto> CreateAsync(CreateReflectionRequest request, CancellationToken cancellationToken = default)
    {
        if (!VerseKey.TryParse(request.StartVerseKey, out var start) || !VerseKey.TryParse(request.EndVerseKey, out var end))
            throw new ValidationException("The passage for this reflection is not valid.");

        Reflection reflection;
        try
        {
            reflection = Reflection.Create(currentUser.RequireUserId(), VerseRange.Create(start, end), request.Text, request.Prompt);
        }
        catch (ArgumentException ex)
        {
            throw new ValidationException(ex.Message);
        }

        reflections.Add(reflection);
        await reflections.SaveChangesAsync(cancellationToken);
        return ToDto(reflection);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var reflection = await reflections.GetAsync(currentUser.RequireUserId(), id, cancellationToken)
                         ?? throw new NotFoundException("Reflection not found.");
        reflections.Remove(reflection);
        await reflections.SaveChangesAsync(cancellationToken);
    }

    private static ReflectionDto ToDto(Reflection r)
    {
        VerseKey.TryParse(r.StartVerseKey, out var start);
        VerseKey.TryParse(r.EndVerseKey, out var end);
        return new ReflectionDto(
            r.Id, r.StartVerseKey, r.EndVerseKey,
            ReadingPlanService.Label(VerseRange.Create(start, end)),
            r.Prompt, r.Text, r.CreatedAt);
    }
}
