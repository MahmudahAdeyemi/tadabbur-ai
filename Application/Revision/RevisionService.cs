using Application.Common;
using Application.Memorisation;
using Application.Quran;
using Domain.Quran;
using Domain.Revision;

namespace Application.Revision;

public interface IRevisionRepository
{
    Task<HifzProfile?> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default);
    void AddProfile(HifzProfile profile);
    Task<IReadOnlyList<RevisionPage>> ListPagesAsync(Guid userId, CancellationToken cancellationToken = default);
    Task<RevisionPage?> GetPageAsync(Guid userId, int page, CancellationToken cancellationToken = default);
    void AddPage(RevisionPage page);
    void RemovePage(RevisionPage page);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>What the user has memorised (by juz, surah or single pages) and how much time they have.</summary>
public sealed record SetHifzRequest(int DailyMinutes, IReadOnlyList<int>? Juz, IReadOnlyList<int>? Surahs, IReadOnlyList<int>? Pages);

public sealed record RateRequest(RevisionRating Rating);

public sealed record RevisionQueueItemDto(
    int Page,
    int Juz,
    string Surahs,
    string FirstVerseKey,
    string LastVerseKey,
    RevisionRating? LastRating,
    int DaysOverdue,
    bool FirstTime);

public sealed record JuzStrengthDto(
    int Juz,
    int FirstPage,
    int LastPage,
    int TotalPages,
    int MemorisedPages,
    int Strong,
    int Okay,
    int Weak,
    int NotYetRevised,
    int Due);

public sealed record RevisionOverviewDto(
    bool HasProfile,
    int DailyMinutes,
    int PagesPerDay,
    int NewVersesPerDay,
    int MemorisedPages,
    int DueCount,
    IReadOnlyList<RevisionQueueItemDto> Today,
    IReadOnlyList<RevisionQueueItemDto> DoneToday,
    IReadOnlyList<JuzStrengthDto> Juz,
    IReadOnlyList<int> Pages);

public sealed record RevisionVerseDto(
    string VerseKey,
    int Surah,
    int Verse,
    string ArabicText,
    string FirstWords,
    string? Translation,
    string? AudioUrl);

public sealed record RevisionPageDto(
    int Page,
    int Juz,
    string Surahs,
    bool InRevision,
    RevisionRating? LastRating,
    DateOnly? DueOn,
    string? ReciterName,
    IReadOnlyList<RevisionVerseDto> Verses);

public sealed record RateResultDto(int Page, RevisionRating Rating, int IntervalDays, DateOnly NextDueOn);

public interface IRevisionService
{
    Task<RevisionOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default);
    Task<RevisionOverviewDto> SetHifzAsync(SetHifzRequest request, CancellationToken cancellationToken = default);
    Task<RevisionPageDto> GetPageAsync(int page, CancellationToken cancellationToken = default);
    Task<RateResultDto> RateAsync(int page, RateRequest request, CancellationToken cancellationToken = default);

    /// <summary>Gives a new demo account the sample hifz (see <see cref="SampleHifz"/>).</summary>
    Task SeedSampleAsync(Guid userId, CancellationToken cancellationToken = default);
}

public sealed class RevisionService(
    IRevisionRepository repository,
    IVerseStudyService verses,
    IRecitationAudio audio,
    ICurrentUser currentUser,
    IClock clock) : IRevisionService
{
    /// <summary>How many words of a verse are shown as the hint in "test yourself".</summary>
    public const int HintWords = 2;

    public async Task<RevisionOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        var userId = currentUser.RequireUserId();
        var profile = await repository.GetProfileAsync(userId, cancellationToken);
        var pages = await repository.ListPagesAsync(userId, cancellationToken);
        return BuildOverview(profile, pages, clock.Today);
    }

    public async Task<RevisionOverviewDto> SetHifzAsync(SetHifzRequest request, CancellationToken cancellationToken = default)
    {
        if (!HifzProfile.AllowedMinutes.Contains(request.DailyMinutes))
            throw new ValidationException($"Please choose a daily time of {string.Join(", ", HifzProfile.AllowedMinutes)} minutes.");

        var selected = new SortedSet<int>();
        foreach (var juz in request.Juz ?? [])
        {
            if (!MushafPages.IsValidJuz(juz)) throw new ValidationException($"Juz {juz} doesn't exist. Choose 1 to 30.");
            selected.UnionWith(MushafPages.PagesInJuz(juz));
        }
        foreach (var surah in request.Surahs ?? [])
        {
            if (!SurahMetadata.IsValidSurah(surah)) throw new ValidationException($"Surah {surah} doesn't exist. Choose 1 to 114.");
            selected.UnionWith(MushafPages.PagesForSurah(surah));
        }
        foreach (var page in request.Pages ?? [])
        {
            if (!MushafPages.IsValidPage(page)) throw new ValidationException($"Page {page} doesn't exist. Choose 1 to 604.");
            selected.Add(page);
        }

        var userId = currentUser.RequireUserId();
        var today = clock.Today;
        var profile = await repository.GetProfileAsync(userId, cancellationToken);
        if (profile is null)
        {
            profile = HifzProfile.Create(userId, request.DailyMinutes, clock.UtcNow);
            repository.AddProfile(profile);
        }
        else
        {
            profile.ChangeDailyMinutes(request.DailyMinutes, clock.UtcNow);
        }

        var existing = (await repository.ListPagesAsync(userId, cancellationToken)).ToDictionary(p => p.Page);

        // Pages no longer selected leave the cycle.
        foreach (var page in existing.Values.Where(p => !selected.Contains(p.Page)))
            repository.RemovePage(page);

        // New pages are spread over the coming days in mushaf order, a day's worth at a time,
        // so the first cycle is a steady khatm of what they know instead of everything due at once.
        var added = selected.Where(p => !existing.ContainsKey(p)).ToList();
        for (var i = 0; i < added.Count; i++)
            repository.AddPage(RevisionPage.Create(userId, added[i], today.AddDays(i / profile.PagesPerDay)));

        await repository.SaveChangesAsync(cancellationToken);

        var pages = await repository.ListPagesAsync(userId, cancellationToken);
        return BuildOverview(profile, pages, today);
    }

    public async Task<RevisionPageDto> GetPageAsync(int page, CancellationToken cancellationToken = default)
    {
        if (!MushafPages.IsValidPage(page)) throw new ValidationException("Please choose a page between 1 and 604.");

        var userId = currentUser.RequireUserId();
        var range = MushafPages.GetPageRange(page);
        var tracked = await repository.GetPageAsync(userId, page, cancellationToken);
        var passage = await verses.GetPassageAsync(range, cancellationToken);

        var items = passage.Select(v => new RevisionVerseDto(
                v.VerseKey,
                v.Surah,
                v.Verse,
                v.ArabicText,
                FirstWords(v.ArabicText, HintWords),
                v.Translation?.Text,
                audio.UrlFor(VerseKey.Create(v.Surah, v.Verse))))
            .ToList();

        return new RevisionPageDto(
            page,
            MushafPages.JuzOfPage(page),
            SurahsOn(range),
            tracked is not null,
            tracked?.LastRating,
            tracked?.DueOn,
            items.Any(v => v.AudioUrl is not null) ? audio.ReciterName : null,
            items);
    }

    public async Task<RateResultDto> RateAsync(int page, RateRequest request, CancellationToken cancellationToken = default)
    {
        if (!MushafPages.IsValidPage(page)) throw new ValidationException("Please choose a page between 1 and 604.");
        if (!Enum.IsDefined(request.Rating)) throw new ValidationException("Please rate the page Strong, Okay or Weak.");

        var userId = currentUser.RequireUserId();
        var today = clock.Today;
        var tracked = await repository.GetPageAsync(userId, page, cancellationToken);
        if (tracked is null)
        {
            // Revising a page that wasn't in the cycle adds it.
            tracked = RevisionPage.Create(userId, page, today);
            repository.AddPage(tracked);
        }

        tracked.Rate(request.Rating, today);
        await repository.SaveChangesAsync(cancellationToken);
        return new RateResultDto(page, request.Rating, tracked.IntervalDays, tracked.DueOn);
    }

    public async Task SeedSampleAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (await repository.GetProfileAsync(userId, cancellationToken) is not null) return;

        var (profile, pages) = SampleHifz.Build(userId, clock.Today, clock.UtcNow);
        repository.AddProfile(profile);
        foreach (var page in pages) repository.AddPage(page);
        await repository.SaveChangesAsync(cancellationToken);
    }

    internal static RevisionOverviewDto BuildOverview(HifzProfile? profile, IReadOnlyList<RevisionPage> pages, DateOnly today)
    {
        var perDay = profile?.PagesPerDay ?? 0;

        var doneToday = pages.Where(p => p.LastRevisedOn == today).OrderBy(p => p.Page).ToList();
        var due = pages.Where(p => p.IsDue(today)).ToList();

        // Weak pages first, then the longest overdue, then mushaf order.
        var queue = due
            .OrderBy(p => p.LastRating == RevisionRating.Weak ? 0 : 1)
            .ThenByDescending(p => p.DaysOverdue(today))
            .ThenBy(p => p.Page)
            .Take(Math.Max(0, perDay - doneToday.Count))
            .ToList();

        var byJuz = pages.ToLookup(p => MushafPages.JuzOfPage(p.Page));
        var juz = Enumerable.Range(1, MushafPages.JuzCount).Select(j =>
        {
            var inJuz = byJuz[j].ToList();
            var juzPages = MushafPages.PagesInJuz(j);
            return new JuzStrengthDto(
                j,
                juzPages[0],
                juzPages[^1],
                juzPages.Count,
                inJuz.Count,
                inJuz.Count(p => p.LastRating == RevisionRating.Strong),
                inJuz.Count(p => p.LastRating == RevisionRating.Okay),
                inJuz.Count(p => p.LastRating == RevisionRating.Weak),
                inJuz.Count(p => p.LastRating is null),
                inJuz.Count(p => p.IsDue(today)));
        }).ToList();

        return new RevisionOverviewDto(
            profile is not null,
            profile?.DailyMinutes ?? 0,
            perDay,
            profile?.NewVersesPerDay ?? 0,
            pages.Count,
            due.Count,
            queue.Select(p => ToItem(p, today)).ToList(),
            doneToday.Select(p => ToItem(p, today)).ToList(),
            juz,
            pages.Select(p => p.Page).Order().ToList());
    }

    private static RevisionQueueItemDto ToItem(RevisionPage p, DateOnly today)
    {
        var range = MushafPages.GetPageRange(p.Page);
        return new RevisionQueueItemDto(
            p.Page,
            MushafPages.JuzOfPage(p.Page),
            SurahsOn(range),
            range.Start.ToString(),
            range.End.ToString(),
            p.LastRating,
            p.DaysOverdue(today),
            p.TimesRevised == 0);
    }

    private static string SurahsOn(VerseRange range) =>
        string.Join(", ", Enumerable.Range(range.Start.Surah, range.End.Surah - range.Start.Surah + 1).Select(SurahMetadata.GetName));

    /// <summary>The first few words of a verse, used as the hint when testing yourself.</summary>
    internal static string FirstWords(string arabic, int count)
    {
        // Skip stand-alone pause marks (e.g. ۖ) so the hint is real words.
        var words = arabic.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Where(HasLetter);
        return string.Join(' ', words.Take(count));
    }

    private static bool HasLetter(string word) => word.Any(c => c is >= '\u0621' and <= '\u064A' or >= '\u0671' and <= '\u06D3');
}
