using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Identity;

/// <summary>
/// Creates a fresh, private demo account for each "Try the demo" click, so every visitor
/// (e.g. each judge) starts from onboarding and never sees anyone else's reflections.
/// </summary>
public static class DemoAccounts
{
    public const string EmailDomain = "demo.tadabbur.app";

    public static async Task<ApplicationUser> CreateAsync(UserManager<ApplicationUser> userManager)
    {
        var email = $"guest-{Convert.ToHexString(RandomNumberGenerator.GetBytes(5)).ToLowerInvariant()}@{EmailDomain}";
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            IsDemo = true,
        };

        // Nobody logs in to a demo account with a password; it gets a long random one that is never stored.
        var password = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)) + "aA1!";
        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Could not create a demo account: {errors}");
        }

        return user;
    }
}
