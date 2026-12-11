using Application.Common;
using Domain.Quran;

namespace Application.Quran;

public interface IVerseStudyService
{
    /// <summary>Returns null if the verse could not be found at the source.</summary>
    Task<VerseStudyDto?> GetVerseStudyAsync(VerseKey key, CancellationToken cancellationToken = default);

    /// <summary>Arabic and translation for a range of verses (at most <see cref="MaxPassageVerses"/>).</summary>
    Task<IReadOnlyList<PassageVerseDto>> GetPassageAsync(VerseRange range, CancellationToken cancellationToken = default);
}

public sealed class VerseStudyService(IQuranContentProvider contentProvider) : IVerseStudyService
{
    public const int MaxPassageVerses = 100;

    public async Task<VerseStudyDto?> GetVerseStudyAsync(VerseKey key, CancellationToken cancellationToken = default)
    {
        // Fetch verse + translation and tafsir at the same time.
        var verseTask = contentProvider.GetVerseWithTranslationAsync(key, cancellationToken);
        var tafsirTask = contentProvider.GetTafsirAsync(key, cancellationToken);
        await Task.WhenAll(verseTask, tafsirTask);

        var verseResult = await verseTask;
        if (verseResult is null) return null;

        var (verse, translation) = verseResult.Value;
        return new VerseStudyDto(verse.VerseKey, verse.ArabicText, translation, await tafsirTask);
    }

    public Task<IReadOnlyList<PassageVerseDto>> GetPassageAsync(VerseRange range, CancellationToken cancellationToken = default)
    {
        if (range.Count > MaxPassageVerses)
            throw new ValidationException($"A passage can have at most {MaxPassageVerses} verses.");

        return contentProvider.GetPassageAsync(range, cancellationToken);
    }
}
