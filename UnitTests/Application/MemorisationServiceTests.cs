using Application.Common;
using Application.Memorisation;
using Application.Quran;
using Domain.Memorisation;
using Domain.Quran;
using UnitTests.Fakes;

namespace UnitTests.Application;

public class MemorisationServiceTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    private sealed class FakeUser : ICurrentUser
    {
        public Guid? UserId => MemorisationServiceTests.UserId;
        public bool IsAuthenticated => true;
    }

    private sealed class FakeClock : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);
        public DateOnly Today => DateOnly.FromDateTime(UtcNow.UtcDateTime);
    }

    private sealed class Store : IMemorisationRepository
    {
        public List<MemorisationEntry> Entries { get; } = [];
        public Task<IReadOnlyList<MemorisationEntry>> ListForSurahAsync(Guid userId, int surah, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<MemorisationEntry>>(Entries.Where(e => e.UserId == userId && e.Surah == surah).ToList());
        public Task<MemorisationEntry?> GetAsync(Guid userId, int surah, int verse, CancellationToken ct = default) =>
            Task.FromResult(Entries.SingleOrDefault(e => e.UserId == userId && e.Surah == surah && e.Verse == verse));
        public Task<MemorisationEntry?> GetLatestAsync(Guid userId, CancellationToken ct = default) =>
            Task.FromResult(Entries.Where(e => e.UserId == userId).OrderByDescending(e => e.UpdatedAt).FirstOrDefault());
        public Task<int> CountMemorisedAsync(Guid userId, CancellationToken ct = default) =>
            Task.FromResult(Entries.Count(e => e.UserId == userId && e.Status == MemorisationStatus.Memorised));
        public void Add(MemorisationEntry entry) => Entries.Add(entry);
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakeVerses : IVerseStudyService
    {
        public Task<VerseStudyDto?> GetVerseStudyAsync(VerseKey key, CancellationToken ct = default) => Task.FromResult<VerseStudyDto?>(null);
        public Task<IReadOnlyList<PassageVerseDto>> GetPassageAsync(VerseRange range, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<PassageVerseDto>>(range.Verses()
                .Select(v => new PassageVerseDto(v.ToString(), v.Surah, v.Verse, "عربي", new VerseTranslation("t", "s"))).ToList());
    }

    private sealed class FakeAudio : IRecitationAudio
    {
        public string ReciterName => "Alafasy";
        public string? UrlFor(VerseKey verse) => $"https://cdn/{verse.Surah:D3}{verse.Verse:D3}.mp3";
    }

    private static RevisionStore LastRevision = new();

    private static (MemorisationService Service, Store Store, FakeClock Clock) Create()
    {
        var store = new Store();
        var clock = new FakeClock();
        LastRevision = new RevisionStore();
        return (new MemorisationService(store, new FakeVerses(), new FakeAudio(), LastRevision, new FakeUser(), clock), store, clock);
    }

    [Fact]
    public async Task Memorising_a_verse_puts_its_page_into_revision_from_tomorrow()
    {
        var (service, _, clock) = Create();
        await service.SetStatusAsync("67:1", new SetStatusRequest(MemorisationStatus.Memorised));
        await service.SetStatusAsync("67:2", new SetStatusRequest(MemorisationStatus.Memorised)); // same page, not added twice
        await service.SetStatusAsync("1:1", new SetStatusRequest(MemorisationStatus.NeedsPractice)); // not memorised: no page

        var page = Assert.Single(LastRevision.Pages);
        Assert.Equal(562, page.Page); // Al-Mulk starts on page 562
        Assert.Equal(clock.Today.AddDays(1), page.DueOn);
    }

    [Fact]
    public async Task Section_is_limited_to_20_verses_and_has_audio()
    {
        var (service, _, _) = Create();
        var section = await service.GetSectionAsync(67, null, null); // Al-Mulk has 30 verses

        Assert.Equal(1, section.From);
        Assert.Equal(20, section.To);
        Assert.Equal(20, section.Verses.Count);
        Assert.Equal("https://cdn/067001.mp3", section.Verses[0].AudioUrl);
    }

    [Fact]
    public async Task Section_is_clamped_to_the_surah()
    {
        var (service, _, _) = Create();
        var section = await service.GetSectionAsync(112, 1, 50); // Al-Ikhlas has 4 verses
        Assert.Equal(4, section.Verses.Count);
        await Assert.ThrowsAsync<ValidationException>(() => service.GetSectionAsync(115, null, null));
    }

    [Fact]
    public async Task Marking_a_verse_twice_updates_the_same_entry()
    {
        var (service, store, _) = Create();
        await service.SetStatusAsync("67:1", new SetStatusRequest(MemorisationStatus.NeedsPractice));
        await service.SetStatusAsync("67:1", new SetStatusRequest(MemorisationStatus.Memorised));

        var entry = Assert.Single(store.Entries);
        Assert.Equal(MemorisationStatus.Memorised, entry.Status);

        var section = await service.GetSectionAsync(67, 1, 5);
        Assert.Equal(1, section.MemorisedInSection);
        Assert.Equal(MemorisationStatus.Memorised, section.Verses[0].Status);
    }

    [Fact]
    public async Task Progress_continues_from_the_first_unmemorised_verse_of_the_last_surah()
    {
        var (service, _, clock) = Create();
        await service.SetStatusAsync("112:1", new SetStatusRequest(MemorisationStatus.Memorised));
        clock.UtcNow = clock.UtcNow.AddMinutes(1);
        foreach (var v in new[] { "67:1", "67:2", "67:3", "67:4", "67:5" })
            await service.SetStatusAsync(v, new SetStatusRequest(MemorisationStatus.Memorised));

        var progress = await service.GetProgressAsync();

        Assert.Equal(6, progress.TotalMemorised);
        Assert.Equal("Al-Mulk", progress.LastSurahName);
        Assert.Equal(6, progress.NextVerse);
    }

    [Fact]
    public async Task Invalid_verse_is_rejected() =>
        await Assert.ThrowsAsync<ValidationException>(() =>
            Create().Service.SetStatusAsync("1:8", new SetStatusRequest(MemorisationStatus.Memorised)));
}
