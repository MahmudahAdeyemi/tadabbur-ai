using System.Security.Cryptography;
using Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Persistence;

public static class DatabaseInitialiser
{
    /// <summary>
    /// Runs on startup: applies any pending database migrations, then makes sure
    /// the demo account exists.
    /// </summary>
    public static async Task InitialiseDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DatabaseInitialiser));

        var db = provider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync(cancellationToken);

        await EnsureDemoAccountAsync(provider, logger);
    }

    private static async Task EnsureDemoAccountAsync(IServiceProvider provider, ILogger logger)
    {
        var options = provider.GetRequiredService<IOptions<DemoAccountOptions>>().Value;
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();

        if (await userManager.FindByEmailAsync(options.Email) is not null) return;

        var demo = new ApplicationUser
        {
            UserName = options.Email,
            Email = options.Email,
            EmailConfirmed = true,
            IsDemo = true,
        };

        // Nobody logs in to the demo account with a password (the "Try the demo" button
        // signs in directly), so give it a long random one that is never stored anywhere.
        var password = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)) + "aA1!";
        var result = await userManager.CreateAsync(demo, password);

        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Could not create the demo account: {errors}");
        }

        logger.LogInformation("Created demo account {Email}", options.Email);
    }
}
