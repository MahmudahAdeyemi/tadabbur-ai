using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Api;

/// <summary>
/// Limits that protect the free Gemini quota and stop anyone creating
/// thousands of demo accounts.
/// </summary>
public static class RateLimits
{
    public const string Ai = "ai";
    public const string Demo = "demo";

    public static IServiceCollection AddAppRateLimits(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // AI calls: 12 per minute per signed-in user.
            options.AddPolicy(Ai, context => RateLimitPartition.GetFixedWindowLimiter(
                context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? IpOf(context),
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 12, Window = TimeSpan.FromMinutes(1) }));

            // Demo accounts: 10 per 10 minutes per IP address.
            options.AddPolicy(Demo, context => RateLimitPartition.GetFixedWindowLimiter(
                IpOf(context),
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(10) }));

            options.OnRejected = async (context, token) =>
            {
                context.HttpContext.Response.ContentType = "application/problem+json";
                await context.HttpContext.Response.WriteAsJsonAsync(new
                {
                    title = "Too many requests",
                    status = 429,
                    detail = "You're going a bit fast. Please wait a minute and try again.",
                }, token);
            };
        });

        return services;
    }

    private static string IpOf(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
}
