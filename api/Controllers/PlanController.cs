using Application.Reading;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Authorize]
[Route("api/plan")]
public sealed class PlanController(IReadingPlanService planService) : ControllerBase
{
    /// <summary>The signed-in user's reading plan. 404 means onboarding hasn't been done yet.</summary>
    [HttpGet]
    [ProducesResponseType<PlanDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var plan = await planService.GetMyPlanAsync(cancellationToken);
        return plan is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "No reading plan yet")
            : Ok(plan);
    }

    /// <summary>Creates (or replaces) the plan from the onboarding answers.</summary>
    [HttpPost]
    [ProducesResponseType<PlanDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<PlanDto> Create(CreatePlanRequest request, CancellationToken cancellationToken) =>
        await planService.CreatePlanAsync(request, cancellationToken);

    /// <summary>Today's session: plan summary plus the verses of the current portion.</summary>
    [HttpGet("today")]
    [ProducesResponseType<TodaySessionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<TodaySessionDto> Today(CancellationToken cancellationToken) =>
        await planService.GetTodayAsync(cancellationToken);

    /// <summary>Marks the current portion as read, optionally with a reflection.</summary>
    [HttpPost("today/complete")]
    [ProducesResponseType<CompleteSessionResult>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<CompleteSessionResult> Complete(CompleteSessionRequest request, CancellationToken cancellationToken) =>
        await planService.CompleteTodayAsync(request, cancellationToken);
}
