using Domain.Quran;

namespace Application.Quran;

/// <summary>
/// Port to the outside source of Quran content. The Application layer only knows this interface;
/// Infrastructure decides which provider (Quran Foundation today) actually answers it.
/// </summary>
public interface IQuranContentProvider
{
    /// <summary>Returns null if the source has no such verse.</summary>
    Task<(VerseText Verse, VerseTranslation? Translation)?> GetVerseWithTranslationAsync(
        VerseKey key, CancellationToken cancellationToken = default);

    /// <summary>Returns null if the source has no tafsir for this verse.</summary>
    Task<VerseTafsir?> GetTafsirAsync(VerseKey key, CancellationToken cancellationToken = default);

    /// <summary>Arabic text and translation for every verse in a range, in order.</summary>
    Task<IReadOnlyList<PassageVerseDto>> GetPassageAsync(VerseRange range, CancellationToken cancellationToken = default);

    /// <summary>Lists the translations available, optionally only those in one language (e.g. "english").</summary>
    Task<IReadOnlyList<TranslationResource>> GetTranslationResourcesAsync(
        string? language, CancellationToken cancellationToken = default);
}
