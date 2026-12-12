using Application.Revision;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Api.Controllers;

/// <summary>
/// Extra auth endpoints next to the built-in ones (register, login, refresh) that
/// Program.cs maps under /api/auth.
/// </summary>
[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IRevisionService revision) : ControllerBase
{
    /// <summary>Creates a fresh demo account and signs in to it. Returns the same tokens as /api/auth/login.</summary>
    [HttpPost("demo")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimits.Demo)]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Demo(CancellationToken cancellationToken)
    {
        var demo = await DemoAccounts.CreateAsync(userManager);

        // Demo accounts start with a sample hifz (Juz 29–30) so the revision features have something to show.
        await revision.SeedSampleAsync(demo.Id, cancellationToken);

        // Writing a bearer sign-in produces the token JSON response.
        signInManager.AuthenticationScheme = IdentityConstants.BearerScheme;
        await signInManager.SignInAsync(demo, isPersistent: false);
        return new EmptyResult();
    }

    /// <summary>The signed-in user's basic details.</summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType<MeResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Me()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();
        return Ok(new MeResponse(user.Email ?? string.Empty, user.IsDemo));
    }

    public sealed record MeResponse(string Email, bool IsDemo);
}
