using Application.Common;
using Application.Quran;
using Application.Reading;
using Application.Reflections;
using Domain.Quran;
using Domain.Reading;
using Domain.Reflections;

namespace UnitTests.Application;

public class ReadingPlanServiceTests
{
    private static readonly Guid UserId = Guid.NewGuid();

    private sealed class FakeUser(Guid? id) : ICurrentUser
    {
        public Guid? UserId => id;
        public bool IsAuthenticated => id is not null;
    }

    private sealed class FakeClock : IClock
    {
        public DateOnly Today { get; set; } = new(2026, 12, 11);
        public DateTimeOffset UtcNow => Today.ToDateTime(TimeOnly.MinValue);
    }

    private sealed class Store : IReadingPlanRepository, IReflectionRepository
    {
        public List<ReadingPlan> Plans { get; } = [];
        public List<Reflection> Reflections { get; } = [];
        public int Saves { get; private set; }

        public Task<ReadingPlan?> GetForUserAsync(Guid userId, CancellationToken ct = default) =>
            Task.FromResult(Plans.SingleOrDefault(p => p.UserId == userId));
        public void Add(ReadingPlan plan) => Plans.Add(plan);
        public void Remove(ReadingPlan plan) => Plans.Remove(plan);

        public Task<IReadOnlyList<Reflection>> ListForUserAsync(Guid userId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Reflection>>(Reflections.Where(r => r.UserId == userId).ToList());
        public Task<Reflection?> GetAsync(Guid userId, Guid id, CancellationToken ct = default) =>
            Task.FromResult(Reflections.SingleOrDefault(r => r.UserId == userId && r.Id == id));
        public void Add(Reflection reflection) => Reflections.Add(reflection);
        public void Remove(Reflection reflection) => Reflections.Remove(reflection);

        public Task SaveChangesAsync(CancellationToken ct = default) { Saves++; return Task.CompletedTask; }
    }

    private sealed class FakeVerses : IVerseStudyService
    {
        public Task<VerseStudyDto?> GetVerseStudyAsync(VerseKey key, CancellationToken ct = default) => Task.FromResult<VerseStudyDto?>(null);
        public Task<IReadOnlyList<PassageVerseDto>> GetPassageAsync(VerseRange range, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<PassageVerseDto>>(range.Verses().Select(v => new PassageVerseDto(v.ToString(), v.Surah, v.Verse, "عربي", null)).ToList());
    }

    private static (ReadingPlanService Service, Store Store, FakeClock Clock) Create(Guid? user = null)
    {
        var store = new Store();
        var clock = new FakeClock();
        var service = new ReadingPlanService(store, store, new FakeVerses(), new FakeUser(user ?? UserId), clock);
        return (service, store, clock);
    }

    [Fact]
    public async Task No_plan_before_onboarding()
    {
        var (service, _, _) = Create();
        Assert.Null(await service.GetMyPlanAsync());
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetTodayAsync());
    }

    [Fact]
    public async Task Onboarding_creates_a_plan_with_todays_portion()
    {
        var (service, _, _) = Create();
        var plan = await service.CreatePlanAsync(new CreatePlanRequest(ReadingGoal.Understand, DailyTime.Medium));

        Assert.Equal(6, plan.VersesPerDay);
        Assert.Equal("Al-Fatihah 1:1–7", plan.CurrentPortion!.Label);

        var today = await service.GetTodayAsync();
        Assert.Equal(7, today.Verses.Count);
    }

    [Fact]
    public async Task Running_onboarding_again_replaces_the_plan()
    {
        var (service, store, _) = Create();
        await service.CreatePlanAsync(new CreatePlanRequest(ReadingGoal.Understand, DailyTime.Short));
        await service.CreatePlanAsync(new CreatePlanRequest(ReadingGoal.CompleteQuran, DailyTime.Long));

        var plan = Assert.Single(store.Plans);
        Assert.Equal(ReadingGoal.CompleteQuran, plan.Goal);
    }

    [Fact]
    public async Task Completing_with_a_reflection_saves_both_in_one_go()
    {
        var (service, store, _) = Create();
        await service.CreatePlanAsync(new CreatePlanRequest(ReadingGoal.BuildHabit, DailyTime.Short));
        var savesBefore = store.Saves;

        var result = await service.CompleteTodayAsync(new CompleteSessionRequest(new ReflectionInput("Grateful today.", "What stood out?")));

        Assert.True(result.ReflectionSaved);
        Assert.Equal("1:1", result.CompletedPortion.StartVerseKey);
        Assert.True(result.Plan.CompletedToday);
        Assert.Equal("2:1", result.Plan.CurrentPortion!.StartVerseKey);
        Assert.Single(store.Reflections);
        Assert.Equal(savesBefore + 1, store.Saves);
    }

    [Fact]
    public async Task Coming_back_after_missed_days_shows_a_gentle_count_and_keeps_progress()
    {
        var (service, _, clock) = Create();
        await service.CreatePlanAsync(new CreatePlanRequest(ReadingGoal.BuildHabit, DailyTime.Short));
        await service.CompleteTodayAsync(new CompleteSessionRequest(null));

        clock.Today = clock.Today.AddDays(3);
        var plan = (await service.GetMyPlanAsync())!;

        Assert.Equal(2, plan.MissedDays);
        Assert.Equal(7, plan.VersesRead);
        Assert.False(plan.CompletedToday);
    }

    [Fact]
    public async Task Signed_out_requests_are_refused()
    {
        var store = new Store();
        var service = new ReadingPlanService(store, store, new FakeVerses(), new FakeUser(null), new FakeClock());
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetMyPlanAsync());
    }
}
