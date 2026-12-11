namespace Application.Common;

/// <summary>The current date and time. An interface so tests can control "today".</summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
    DateOnly Today { get; }
}

public static class CurrentUserExtensions
{
    /// <summary>The signed-in user's id, or an error if the request isn't signed in.</summary>
    public static Guid RequireUserId(this ICurrentUser currentUser) =>
        currentUser.UserId ?? throw new UnauthorizedAccessException("You need to be signed in.");
}
