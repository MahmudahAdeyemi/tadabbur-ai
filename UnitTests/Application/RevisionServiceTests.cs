using Application.Common;
using Application.Memorisation;
using Application.Quran;
using Application.Revision;
using Domain.Quran;
using Domain.Revision;
using UnitTests.Fakes;

namespace UnitTests.Application;

public class RevisionServiceTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    private sealed class FakeUser : ICurrentUser
    {
        public Guid? UserId => RevisionServiceTests.UserId;
        public bool IsAuthenticated => true;
    }

    private sealed class FakeClock : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 12, 10, 0, 0, TimeSpan.Zero);
        public DateOnly Today => DateOnly.FromDateTime(UtcNow.UtcDateTime);
    }

    private sealed class FakeVerses : IVerseStudyService
    {
        public Task<VerseStudyDto?> GetVerseStudyAsync(VerseKey key, CancellationToken ct = default) => Task.FromResult<VerseStudyDto?>(null);
        public Task<IReadOnlyList<PassageVerseDto>> GetPassageAsync(VerseRange range, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<PassageVerseDto>>(range.Verses()
                .Select(v => new PassageVerseDto(v.ToString(), v.Surah, v.Verse, "ۖ قُلْ هُوَ ٱللَّهُ أَحَدٌ", new VerseTranslation("t", "s"))).ToList());
    }

    private sealed class FakeAudio : IRecitationAudio
    {
        public string ReciterName => "Alafasy";
        public string? UrlFor(VerseKey verse) => $"https://cdn/{verse.Surah:D3}{verse.Verse:D3}.mp3";
    }

    private static (RevisionService Service, RevisionStore Store, FakeClock Clock) Create()
    {
        var store = new RevisionStore();
        var clock = new FakeClock();
        return (new RevisionService(store, new FakeVerses(), new FakeAudio(), new FakeUser(), clock), store, clock);
    }

    [Fact]
    public async Task Without_a_profile_the_overview_is_empty()
    {
        var (service, _, _) = Create();
        var overview = await service.GetOverviewAsync();
        Assert.False(overview.HasProfile);
        Assert.Empty(overview.Today);
        Assert.Equal(30, overview.Juz.Count);
    }

    [Fact]
    public async Task Setting_hifz_spreads_pages_by_daily_time()
    {
        var (service, store, clock) = Create();
        var overview = await service.SetHifzAsync(new SetHifzRequest(10, [30], [67], null)); // 10 min = 5 pages a day

        Assert.True(overview.HasProfile);
        Assert.Equal(23 + 3, overview.MemorisedPages); // juz 30 (582–604) + Al-Mulk (562–564)
        Assert.Equal(5, overview.PagesPerDay);
        Assert.Equal([562, 563, 564, 582, 583], overview.Today.Select(p => p.Page));
        Assert.All(overview.Today, p => Assert.True(p.FirstTime));
        Assert.Equal(clock.Today.AddDays(5), store.Pages.Max(p => p.DueOn)); // 26 pages / 5 a day = 6 days
        var juz30 = overview.Juz[29];
        Assert.Equal(23, juz30.MemorisedPages);
        Assert.Equal(23, juz30.NotYetRevised);
    }

    [Fact]
    public async Task Rating_moves_a_page_out_of_today_and_into_done()
    {
        var (service, _, clock) = Create();
        await service.SetHifzAsync(new SetHifzRequest(5, null, [67], null)); // 2 pages a day

        var result = await service.RateAsync(562, new RateRequest(RevisionRating.Strong));
        Assert.Equal(clock.Today.AddDays(4), result.NextDueOn);

        var overview = await service.GetOverviewAsync();
        Assert.Equal([563], overview.Today.Select(p => p.Page)); // only one slot left today
        Assert.Equal([562], overview.DoneToday.Select(p => p.Page));
        Assert.Equal(1, overview.Juz[28].Strong);
    }

    [Fact]
    public async Task Weak_and_overdue_pages_come_first()
    {
        var (service, _, clock) = Create();
        await service.SetHifzAsync(new SetHifzRequest(5, [30], null, null));
        await service.RateAsync(600, new RateRequest(RevisionRating.Weak));

        clock.UtcNow = clock.UtcNow.AddDays(1);
        var overview = await service.GetOverviewAsync();
        Assert.Equal(600, overview.Today[0].Page);
        Assert.Equal(RevisionRating.Weak, overview.Today[0].LastRating);
        Assert.Equal(582, overview.Today[1].Page); // due yesterday, so overdue
    }

    [Fact]
    public async Task Changing_hifz_keeps_history_and_drops_unselected_pages()
    {
        var (service, store, _) = Create();
        await service.SetHifzAsync(new SetHifzRequest(10, null, [67, 112], null));
        await service.RateAsync(562, new RateRequest(RevisionRating.Strong));

        await service.SetHifzAsync(new SetHifzRequest(20, null, [67], null));
        Assert.Equal([562, 563, 564], store.Pages.Select(p => p.Page).Order());
        Assert.Equal(RevisionRating.Strong, store.Pages.Single(p => p.Page == 562).LastRating);
    }

    [Fact]
    public async Task Invalid_requests_are_rejected()
    {
        var (service, _, _) = Create();
        await Assert.ThrowsAsync<ValidationException>(() => service.SetHifzAsync(new SetHifzRequest(7, [1], null, null)));
        await Assert.ThrowsAsync<ValidationException>(() => service.SetHifzAsync(new SetHifzRequest(10, [31], null, null)));
        await Assert.ThrowsAsync<ValidationException>(() => service.RateAsync(0, new RateRequest(RevisionRating.Okay)));
        await Assert.ThrowsAsync<ValidationException>(() => service.RateAsync(1, new RateRequest((RevisionRating)9)));
    }

    [Fact]
    public async Task Page_has_hint_words_without_pause_marks_and_audio()
    {
        var (service, _, _) = Create();
        var page = await service.GetPageAsync(604);
        Assert.Equal("112:1", page.Verses[0].VerseKey);
        Assert.Equal("قُلْ هُوَ", page.Verses[0].FirstWords);
        Assert.Equal("Al-Ikhlas, Al-Falaq, An-Nas", page.Surahs);
        Assert.Equal("Alafasy", page.ReciterName);
        Assert.False(page.InRevision);
    }
}

public class SampleHifzTests
{
    [Fact]
    public void Sample_has_a_queue_and_a_mixed_strength_map()
    {
        var today = new DateOnly(2026, 12, 12);
        var (profile, pages) = SampleHifz.Build(Guid.NewGuid(), today, DateTimeOffset.UtcNow);
        var overview = RevisionService.BuildOverview(profile, pages, today);

        Assert.Equal(43, overview.MemorisedPages); // juz 29 (20 pages) + juz 30 (23 pages)
        Assert.Equal(5, overview.Today.Count);
        Assert.Equal(RevisionRating.Weak, overview.Today[0].LastRating);
        Assert.Empty(overview.DoneToday);
        var juz30 = overview.Juz[29];
        Assert.True(juz30.Strong > 0 && juz30.Okay > 0 && juz30.Weak > 0 && juz30.NotYetRevised == 6);
    }
}
