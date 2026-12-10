using Application.Quran;
using Domain.Quran;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/verses")]
public sealed class VersesController(IVerseStudyService verseStudyService) : ControllerBase
{
    /// <summary>Arabic text, translation and tafsir for one verse. Example: GET /api/verses/2:286</summary>
    [HttpGet("{verseKey}")]
    [ProducesResponseType<VerseStudyDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> GetVerse(string verseKey, CancellationToken cancellationToken)
    {
        if (!VerseKey.TryParse(verseKey, out var key))
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Invalid verse reference",
                detail: $"'{verseKey}' is not a valid verse. Use surah:verse, e.g. 2:286.");
        }

        var result = await verseStudyService.GetVerseStudyAsync(key, cancellationToken);
        if (result is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Verse not found",
                detail: $"The content source returned no verse for {key}.");
        }

        return Ok(result);
    }
}