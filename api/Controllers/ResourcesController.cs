using Application.Quran;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("api/resources")]
public sealed class ResourcesController(IQuranResourceService resourceService) : ControllerBase
{
    /// <summary>Translations the app can use. Example: GET /api/resources/translations?language=english</summary>
    [HttpGet("translations")]
    [ProducesResponseType<IReadOnlyList<TranslationResource>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> GetTranslations([FromQuery] string? language, CancellationToken cancellationToken)
        => Ok(await resourceService.GetTranslationsAsync(language, cancellationToken));
}