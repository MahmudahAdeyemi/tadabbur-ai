namespace Application.Common;

/// <summary>
/// Who is making the current request. Application services use this instead of
/// reading HTTP or Identity details directly.
/// </summary>
public interface ICurrentUser
{
    /// <summary>Null when the request is not signed in.</summary>
    Guid? UserId { get; }

    bool IsAuthenticated { get; }
}
