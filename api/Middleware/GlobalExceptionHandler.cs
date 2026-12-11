using Application.Common;
using Application.Quran;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Api.Middleware;

/// <summary>Turns unhandled exceptions into clean ProblemDetails JSON instead of stack traces.</summary>
public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger,
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, "Please check your request"),
            NotFoundException => (StatusCodes.Status404NotFound, "Not found"),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "Please sign in"),
            AiUnavailableException => (StatusCodes.Status503ServiceUnavailable, "The AI is unavailable right now"),
            QuranContentUnavailableException => (StatusCodes.Status502BadGateway, "Quran content is unavailable right now"),
            _ => (StatusCodes.Status500InternalServerError, "Something went wrong")
        };

        // Expected problems (bad input, not found...) are not server errors.
        if (status >= 500) logger.LogError(exception, "Request failed: {Title}", title);
        else logger.LogInformation("Request rejected ({Status}): {Message}", status, exception.Message);

        // These messages are written for users, so they are safe to show in production too.
        var showMessage = exception is ValidationException or NotFoundException or AiUnavailableException or UnauthorizedAccessException;

        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                // Show the real reason only while developing.
                Detail = showMessage || httpContext.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment()
                    ? exception.Message
                    : null
            }
        });
    }
}