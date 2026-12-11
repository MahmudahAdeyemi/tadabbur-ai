using Application.Memorisation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Authorize]
[Route("api/memorise")]
public sealed class MemoriseController(IMemorisationService memorisation) : ControllerBase
{
    /// <summary>All 114 surahs with their verse counts (for the picker).</summary>
    [HttpGet("surahs")]
    [ProducesResponseType<IReadOnlyList<SurahSummaryDto>>(StatusCodes.Status200OK)]
    public IReadOnlyList<SurahSummaryDto> Surahs() => memorisation.ListSurahs();

    /// <summary>Verses to practise (up to 20), with audio and the user's status for each. Example: GET /api/memorise/67?from=1&amp;to=10</summary>
    [HttpGet("{surah:int}")]
    [ProducesResponseType<MemoriseSectionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<MemoriseSectionDto> Section(int surah, [FromQuery] int? from, [FromQuery] int? to, CancellationToken cancellationToken) =>
        await memorisation.GetSectionAsync(surah, from, to, cancellationToken);

    /// <summary>Marks a verse as Memorised or NeedsPractice.</summary>
    [HttpPut("verses/{verseKey}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SetStatus(string verseKey, SetStatusRequest request, CancellationToken cancellationToken)
    {
        await memorisation.SetStatusAsync(verseKey, request, cancellationToken);
        return NoContent();
    }

    /// <summary>Totals and where to continue, for the dashboard.</summary>
    [HttpGet("progress")]
    [ProducesResponseType<MemorisationProgressDto>(StatusCodes.Status200OK)]
    public async Task<MemorisationProgressDto> Progress(CancellationToken cancellationToken) =>
        await memorisation.GetProgressAsync(cancellationToken);
}
