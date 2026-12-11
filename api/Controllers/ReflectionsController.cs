using Application.Reflections;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

/// <summary>The signed-in user's private journal.</summary>
[ApiController]
[Authorize]
[Route("api/reflections")]
public sealed class ReflectionsController(IReflectionService reflectionService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ReflectionDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<ReflectionDto>> List(CancellationToken cancellationToken) =>
        await reflectionService.ListMineAsync(cancellationToken);

    [HttpPost]
    [ProducesResponseType<ReflectionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ReflectionDto> Create(CreateReflectionRequest request, CancellationToken cancellationToken) =>
        await reflectionService.CreateAsync(request, cancellationToken);

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await reflectionService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
