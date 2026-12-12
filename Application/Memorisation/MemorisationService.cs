using Application.Common;
using Application.Quran;
using Application.Revision;
using Domain.Memorisation;
using Domain.Quran;
using Domain.Revision;

namespace Application.Memorisation;

public interface IMemorisationRepository
{
    Task<IReadOnlyList<MemorisationEntry>> ListForSurahAsync(Guid userId, int surah, CancellationToken cancellationToken = default);
    Task<MemorisationEntry?> GetAsync(Guid userId, int surah, int verse, CancellationToken cancellationToken = default);
    Task<MemorisationEntry?> GetLatestAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<int> CountMemorisedAsync(Guid userId, CancellationToken cancellationToken = default);
    void Add(MemorisationEntry entry);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>Where recitation audio files live (configured in Infrastructure).</summary>
public interface IRecitationAudio
{
    /// <summary>Public URL of one verse's recitation, or null if audio isn't configured.</summary>
    string? UrlFor(VerseKey verse);

    string ReciterName { get; }
}

public sealed record SurahSummaryDto(int Number, string Name, int VerseCount);

public sealed record MemoriseVerseDto(
    string VerseKey,
    int Verse,
    string ArabicText,
    string? Translation,
    string? AudioUrl,
    MemorisationStatus? Status);

public sealed record MemoriseSectionDto(
    int Surah,
    string SurahName,
    int SurahVerseCount,
    int From,
    int To,
    string? ReciterName,
    int MemorisedInSection,
    IReadOnlyList<MemoriseVerseDto> Verses);

public sealed record SetStatusRequest(MemorisationStatus Status);

public sealed record MemorisationProgressDto(
    int TotalMemorised,
    int? LastSurah,
    string? LastSurahName,
    int? NextVerse);

public interface IMemorisationService
{
    IReadOnlyList<SurahSummaryDto> ListSurahs();
    Task<MemoriseSectionDto> GetSectionAsync(int surah, int? from, int? to, CancellationToken cancellationToken = default);
    Task SetStatusAsync(string verseKey, SetStatusRequest request, CancellationToken cancellationToken = default);
    Task<MemorisationProgressDto> GetProgressAsync(CancellationToken cancellationToken = default);
}

public sealed class MemorisationService(
    IMemorisationRepository entries,
    IVerseStudyService verses,
    IRecitationAudio audio,
    IRevisionRepository revision,
    ICurrentUser currentUser,
    IClock clock) : IMemorisationService
{
    /// <summary>Most verses shown at once, so practice stays manageable.</summary>
    public const int MaxSectionVerses = 20;

    public IReadOnlyList<SurahSummaryDto> ListSurahs() =>
        Enumerable.Range(1, SurahMetadata.SurahCount)
            .Select(n => new SurahSummaryDto(n, SurahMetadata.GetName(n), SurahMetadata.GetVerseCount(n)))
            .ToList();

    public async Task<MemoriseSectionDto> GetSectionAsync(int surah, int? from, int? to, CancellationToken cancellationToken = default)
    {
        if (!SurahMetadata.IsValidSurah(surah)) throw new ValidationException("Please choose a surah between 1 and 114.");

        var count = SurahMetadata.GetVerseCount(surah);
        var start = Math.Clamp(from ?? 1, 1, count);
        var end = Math.Clamp(to ?? start + MaxSectionVerses - 1, start, count);
        if (end - start + 1 > MaxSectionVerses) end = start + MaxSectionVerses - 1;

        var userId = currentUser.RequireUserId();
        var range = VerseRange.Create(VerseKey.Create(surah, start), VerseKey.Create(surah, end));

        var passageTask = verses.GetPassageAsync(range, cancellationToken);
        var statusTask = entries.ListForSurahAsync(userId, surah, cancellationToken);
        await Task.WhenAll(passageTask, statusTask);

        var statusByVerse = (await statusTask).ToDictionary(e => e.Verse, e => e.Status);
        var items = (await passageTask).Select(v => new MemoriseVerseDto(
                v.VerseKey,
                v.Verse,
                v.ArabicText,
                v.Translation?.Text,
                audio.UrlFor(VerseKey.Create(v.Surah, v.Verse)),
                statusByVerse.TryGetValue(v.Verse, out var s) ? s : null))
            .ToList();

        return new MemoriseSectionDto(
            surah,
            SurahMetadata.GetName(surah),
            count,
            start,
            end,
            audio.UrlFor(VerseKey.Create(surah, start)) is null ? null : audio.ReciterName,
            items.Count(v => v.Status == MemorisationStatus.Memorised),
            items);
    }

    public async Task SetStatusAsync(string verseKey, SetStatusRequest request, CancellationToken cancellationToken = default)
    {
        if (!VerseKey.TryParse(verseKey, out var key)) throw new ValidationException($"'{verseKey}' is not a valid verse.");
        if (!Enum.IsDefined(request.Status)) throw new ValidationException("Please choose a valid status.");

        var userId = currentUser.RequireUserId();
        var existing = await entries.GetAsync(userId, key.Surah, key.Verse, cancellationToken);
        if (existing is null) entries.Add(MemorisationEntry.Create(userId, key, request.Status, clock.UtcNow));
        else existing.SetStatus(request.Status, clock.UtcNow);

        // A newly memorised verse puts its page into the revision cycle, first due tomorrow,
        // so new memorisation (sabaq) flows straight into muraja'ah.
        if (request.Status == MemorisationStatus.Memorised)
        {
            var page = MushafPages.PageOf(key);
            if (await revision.GetPageAsync(userId, page, cancellationToken) is null)
                revision.AddPage(RevisionPage.Create(userId, page, clock.Today.AddDays(1)));
        }

        await entries.SaveChangesAsync(cancellationToken);
        await revision.SaveChangesAsync(cancellationToken);
    }

    public async Task<MemorisationProgressDto> GetProgressAsync(CancellationToken cancellationToken = default)
    {
        var userId = currentUser.RequireUserId();
        var latest = await entries.GetLatestAsync(userId, cancellationToken);
        var total = await entries.CountMemorisedAsync(userId, cancellationToken);
        if (latest is null) return new MemorisationProgressDto(total, null, null, null);

        // "Continue" points at the first verse in that surah not yet memorised.
        var surahEntries = await entries.ListForSurahAsync(userId, latest.Surah, cancellationToken);
        var memorised = surahEntries.Where(e => e.Status == MemorisationStatus.Memorised).Select(e => e.Verse).ToHashSet();
        var count = SurahMetadata.GetVerseCount(latest.Surah);
        int? next = Enumerable.Range(1, count).Cast<int?>().FirstOrDefault(v => !memorised.Contains(v!.Value));

        return new MemorisationProgressDto(total, latest.Surah, SurahMetadata.GetName(latest.Surah), next);
    }
}
