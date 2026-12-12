using Application.Revision;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

/// <summary>Hifz revision (muraja'ah): what the user has memorised, today's pages, and rating each page.</summary>
[ApiController]
[Authorize]
[Route("api/revision")]
public sealed class RevisionController(IRevisionService revision) : ControllerBase
{
    /// <summary>Today's revision queue, pages done today, and strength per juz.</summary>
    [HttpGet]
    [ProducesResponseType<RevisionOverviewDto>(StatusCodes.Status200OK)]
    public async Task<RevisionOverviewDto> Overview(CancellationToken cancellationToken) =>
        await revision.GetOverviewAsync(cancellationToken);

    /// <summary>Sets what the user has memorised (juz, surahs or pages) and their daily time. Example body: { "dailyMinutes": 20, "juz": [30, 29] }</summary>
    [HttpPut("hifz")]
    [ProducesResponseType<RevisionOverviewDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<RevisionOverviewDto> SetHifz(SetHifzRequest request, CancellationToken cancellationToken) =>
        await revision.SetHifzAsync(request, cancellationToken);

    /// <summary>One mushaf page: its verses with hint words, translation and audio.</summary>
    [HttpGet("pages/{page:int}")]
    [ProducesResponseType<RevisionPageDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<RevisionPageDto> Page(int page, CancellationToken cancellationToken) =>
        await revision.GetPageAsync(page, cancellationToken);

    /// <summary>Records how well a page was recited (Strong, Okay or Weak) and schedules the next revision.</summary>
    [HttpPost("pages/{page:int}/rate")]
    [ProducesResponseType<RateResultDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<RateResultDto> Rate(int page, RateRequest request, CancellationToken cancellationToken) =>
        await revision.RateAsync(page, request, cancellationToken);
}
