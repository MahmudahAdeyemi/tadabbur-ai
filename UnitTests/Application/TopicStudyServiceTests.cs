using Application.Common;
using Application.Quran;
using Application.Study;
using Domain.Quran;
using Microsoft.Extensions.Caching.Memory;

namespace UnitTests.Application;

public class TopicStudyServiceTests
{
    private sealed class FakeClock : IClock
    {
        public DateOnly Today { get; set; } = new(2026, 12, 11);
        public DateTimeOffset UtcNow => Today.ToDateTime(TimeOnly.MinValue);
    }

    private sealed class FakeContent : IQuranContentProvider
    {
        public List<string> Fetched { get; } = [];
        public bool HasTafsir { get; init; } = true;

        public Task<(VerseText Verse, VerseTranslation? Translation)?> GetVerseWithTranslationAsync(VerseKey key, CancellationToken ct = default)
        {
            lock (Fetched) Fetched.Add(key.ToString());
            return Task.FromResult<(VerseText, VerseTranslation?)?>((new VerseText(key.ToString(), "نص"), new VerseTranslation($"Meaning of {key}", "M.A.S. Abdel Haleem")));
        }

        public Task<VerseTafsir?> GetTafsirAsync(VerseKey key, CancellationToken ct = default) =>
            Task.FromResult<VerseTafsir?>(HasTafsir ? new VerseTafsir($"<p>Tafsir of {key}</p>", "Ibn Kathir (Abridged)") : null);

        public Task<IReadOnlyList<PassageVerseDto>> GetPassageAsync(VerseRange range, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<PassageVerseDto>>([]);

        public Task<IReadOnlyList<TranslationResource>> GetTranslationResourcesAsync(string? language, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<TranslationResource>>([]);
    }

    private sealed class FakeAi(Func<AiRequest, string> answer) : IAiTextGenerator
    {
        public List<AiRequest> Requests { get; } = [];

        public Task<string> GenerateJsonAsync(AiRequest request, CancellationToken ct = default)
        {
            Requests.Add(request);
            return Task.FromResult(answer(request));
        }
    }

    private static string Outline(params string[] cited) => $$"""
        {"introduction":"Patience is a light.","points":[
          {"title":"Seek help through patience","explanation":"Allah is with the patient.","verseKeys":[{{string.Join(",", cited.Select(c => $"\"{c}\""))}}]},
          {"title":"Invented point","explanation":"Cites a verse we never provided.","verseKeys":["99:1"]}
        ],"reflectionQuestions":["Where do you need patience?"],"closingReminder":"Be patient, صبر Allah is near."}
        """;

    private static TopicStudyService Create(FakeContent content, FakeAi ai) =>
        new(content, ai, new MemoryCache(new MemoryCacheOptions()), new FakeClock());

    [Fact]
    public void All_curated_verses_exist()
    {
        foreach (var topic in TopicCatalog.All)
            foreach (var key in topic.VerseKeys)
                Assert.True(VerseKey.TryParse(key, out _), $"{topic.Slug}: {key} is not a real verse");
    }

    [Fact]
    public void Weekly_suggestions_are_four_different_topics_that_change_each_week()
    {
        var thisWeek = TopicCatalog.ForWeek(new DateOnly(2026, 12, 11));
        var nextWeek = TopicCatalog.ForWeek(new DateOnly(2026, 12, 18));

        Assert.Equal(4, thisWeek.Select(t => t.Slug).Distinct().Count());
        Assert.NotEqual(thisWeek.Select(t => t.Slug), nextWeek.Select(t => t.Slug));
    }

    [Fact]
    public async Task Suggested_topic_uses_hand_picked_verses_without_asking_the_AI_for_references()
    {
        var content = new FakeContent();
        var ai = new FakeAi(_ => Outline("2:153"));

        var result = await Create(content, ai).StudyAsync(new TopicStudyRequest("patience"));

        Assert.True(result.IsSuggestedTopic);
        Assert.Equal("Patience (Sabr)", result.Topic);
        Assert.Single(ai.Requests); // only the outline call
        Assert.Contains("2:153", content.Fetched);
        Assert.Equal(7, result.Verses.Count);
    }

    [Fact]
    public async Task Outline_may_only_cite_verses_that_were_provided()
    {
        var result = await Create(new FakeContent(), new FakeAi(_ => Outline("2:153", "50:50")))
            .StudyAsync(new TopicStudyRequest("patience"));

        var point = Assert.Single(result.Outline!.Points); // the invented point citing 99:1 is dropped
        Assert.Equal(["2:153"], point.VerseKeys);
        Assert.DoesNotContain("صبر", result.Outline!.ClosingReminder);
        Assert.Contains("ONLY the verses and tafsir inside <sources>", StudyPromptsAccessor.OutlineSystem);
    }

    [Fact]
    public async Task Custom_topic_keeps_only_real_verses_suggested_by_the_AI()
    {
        var content = new FakeContent();
        var ai = new FakeAi(r => r.SystemInstruction.Contains("find Quran verses")
            ? """{"isSuitableTopic":true,"verseKeys":["4:135","1:8","nonsense","5:8","4:135"]}"""
            : Outline("4:135"));

        var result = await Create(content, ai).StudyAsync(new TopicStudyRequest("justice"));

        Assert.False(result.IsSuggestedTopic);
        Assert.Equal(["4:135", "5:8"], result.Verses.Select(v => v.VerseKey));
        Assert.Equal(2, ai.Requests.Count);
    }

    [Fact]
    public async Task Works_when_the_source_has_no_tafsir_for_the_verses()
    {
        var ai = new FakeAi(_ => Outline("2:153"));
        var result = await Create(new FakeContent { HasTafsir = false }, ai).StudyAsync(new TopicStudyRequest("patience"));

        Assert.Single(result.Outline!.Points);
        Assert.All(result.Verses, v => Assert.Null(v.TafsirExcerpt));
        Assert.Contains("No tafsir is available for this verse", ai.Requests[0].UserMessage);
    }

    [Fact]
    public async Task Unsuitable_topics_are_refused()
    {
        var ai = new FakeAi(_ => """{"isSuitableTopic":false,"verseKeys":[]}""");
        await Assert.ThrowsAsync<ValidationException>(() =>
            Create(new FakeContent(), ai).StudyAsync(new TopicStudyRequest("make fun of other religions")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    public async Task Topic_must_not_be_empty(string topic) =>
        await Assert.ThrowsAsync<ValidationException>(() =>
            Create(new FakeContent(), new FakeAi(_ => "{}")).StudyAsync(new TopicStudyRequest(topic)));

    [Fact]
    public async Task Results_are_cached_per_topic()
    {
        var ai = new FakeAi(_ => Outline("14:7"));
        var service = Create(new FakeContent(), ai);

        await service.StudyAsync(new TopicStudyRequest("gratitude"));
        await service.StudyAsync(new TopicStudyRequest("Gratitude (Shukr)"));

        Assert.Single(ai.Requests);
    }

    [Fact]
    public async Task If_the_AI_fails_the_verses_and_tafsir_are_still_returned_and_not_cached()
    {
        var calls = 0;
        var ai = new FakeAi(_ => ++calls == 1 ? throw new AiUnavailableException("The AI took too long to answer. Please try again.") : Outline("14:7"));
        var service = Create(new FakeContent(), ai);

        var first = await service.StudyAsync(new TopicStudyRequest("gratitude"));
        Assert.Null(first.Outline);
        Assert.Equal("The AI took too long to answer. Please try again.", first.OutlineError);
        Assert.NotEmpty(first.Verses);
        Assert.All(first.Verses, v => Assert.NotNull(v.TafsirExcerpt));

        var second = await service.StudyAsync(new TopicStudyRequest("gratitude")); // tries the AI again
        Assert.NotNull(second.Outline);
        Assert.Null(second.OutlineError);
    }

    // StudyPrompts is internal; tests can see it through InternalsVisibleTo.
    private static class StudyPromptsAccessor
    {
        public static string OutlineSystem => StudyPrompts.OutlineSystem;
    }
}
