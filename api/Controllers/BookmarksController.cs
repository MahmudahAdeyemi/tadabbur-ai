using Application.Bookmarks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Authorize]
[Route("api/bookmarks")]
public sealed class BookmarksController(IBookmarkService bookmarks) : ControllerBase
{
    /// <summary>The user's bookmarked verses, newest first.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<BookmarkDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<BookmarkDto>> List(CancellationToken cancellationToken) =>
        await bookmarks.ListAsync(cancellationToken);

    /// <summary>Bookmarks a verse. Example body: { "verseKey": "2:255", "note": "Ayat al-Kursi" }</summary>
    [HttpPost]
    [ProducesResponseType<BookmarkDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<BookmarkDto> Add(AddBookmarkRequest request, CancellationToken cancellationToken) =>
        await bookmarks.AddAsync(request, cancellationToken);

    /// <summary>Removes a bookmark (does nothing if it isn't there).</summary>
    [HttpDelete("{verseKey}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Remove(string verseKey, CancellationToken cancellationToken)
    {
        await bookmarks.RemoveAsync(verseKey, cancellationToken);
        return NoContent();
    }
}
