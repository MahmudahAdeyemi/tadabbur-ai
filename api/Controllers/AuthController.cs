using Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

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
    IOptions<DemoAccountOptions> demoOptions) : ControllerBase
{
    /// <summary>Signs in to the shared demo account. Returns the same tokens as /api/auth/login.</summary>
    [HttpPost("demo")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> Demo()
    {
        var demo = await userManager.FindByEmailAsync(demoOptions.Value.Email);
        if (demo is null || !demo.IsDemo)
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, title: "The demo account is not available.");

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
