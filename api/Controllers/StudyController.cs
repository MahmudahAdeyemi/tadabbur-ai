using Application.Study;
using Domain.Quran;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Api.Controllers;

/// <summary>AI study help, always grounded in the verse's tafsir.</summary>
[ApiController]
[Authorize]
[EnableRateLimiting(RateLimits.Ai)]
[Route("api/study")]
public sealed class StudyController(IStudyAssistantService assistant, ITopicStudyService topicStudy) : ControllerBase
{
    /// <summary>Suggested topics for this week (Topic Study / Khutbah Prep).</summary>
    [HttpGet("topics")]
    [DisableRateLimiting]
    [ProducesResponseType<IReadOnlyList<TopicSuggestionDto>>(StatusCodes.Status200OK)]
    public IReadOnlyList<TopicSuggestionDto> Topics() => topicStudy.GetSuggestions();

    /// <summary>Verses on a topic, with their tafsir, and study notes built only from them.</summary>
    [HttpPost("topic")]
    [ProducesResponseType<TopicStudyDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<TopicStudyDto> Topic(TopicStudyRequest request, CancellationToken cancellationToken) =>
        await topicStudy.StudyAsync(request, cancellationToken);

    /// <summary>Explains a verse, or answers a question about it, using only its tafsir.</summary>
    [HttpPost("explain")]
    [ProducesResponseType<ExplanationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ExplanationDto> Explain(ExplainRequest request, CancellationToken cancellationToken) =>
        await assistant.ExplainAsync(request, cancellationToken);

    /// <summary>Three reflection questions for a passage. Example: GET /api/study/reflection-prompts?from=2:255&amp;to=2:260</summary>
    [HttpGet("reflection-prompts")]
    [ProducesResponseType<ReflectionPromptsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ReflectionPrompts([FromQuery] string from, [FromQuery] string to, CancellationToken cancellationToken)
    {
        if (!VerseKey.TryParse(from, out var start) || !VerseKey.TryParse(to, out var end) || end.GlobalIndex < start.GlobalIndex)
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid passage", detail: "Use from=2:255&to=2:260.");

        return Ok(await assistant.GetReflectionPromptsAsync(VerseRange.Create(start, end), cancellationToken));
    }
}
