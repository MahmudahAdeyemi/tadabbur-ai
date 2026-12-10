namespace Application.Quran;

public interface IQuranResourceService
{
    Task<IReadOnlyList<TranslationResource>> GetTranslationsAsync(
        string? language, CancellationToken cancellationToken = default);
}

public sealed class QuranResourceService(IQuranContentProvider contentProvider) : IQuranResourceService
{
    public Task<IReadOnlyList<TranslationResource>> GetTranslationsAsync(
        string? language, CancellationToken cancellationToken = default)
        => contentProvider.GetTranslationResourcesAsync(language, cancellationToken);
}