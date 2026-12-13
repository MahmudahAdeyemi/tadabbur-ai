using Application.Reader;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

/// <summary>The Quran reader: all surahs, and a surah's verses in chunks.</summary>
[ApiController]
[Authorize]
[Route("api/reader")]
public sealed class ReaderController(IReaderService reader) : ControllerBase
{
    /// <summary>All 114 surahs with Arabic name, meaning, revelation place, verse count and starting page.</summary>
    [HttpGet("surahs")]
    [ProducesResponseType<IReadOnlyList<SurahListItemDto>>(StatusCodes.Status200OK)]
    public IReadOnlyList<SurahListItemDto> Surahs() => reader.ListSurahs();

    /// <summary>Up to 40 verses of a surah from a verse, with translation and audio. Example: GET /api/reader/18?from=1</summary>
    [HttpGet("{surah:int}")]
    [ProducesResponseType<ReaderChunkDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ReaderChunkDto> Chunk(int surah, [FromQuery] int? from, CancellationToken cancellationToken) =>
        await reader.GetChunkAsync(surah, from, cancellationToken);
}
