using Microsoft.AspNetCore.Identity;

namespace Infrastructure.Identity;

/// <summary>An account in Tadabbur AI. Email/password handling comes from ASP.NET Core Identity.</summary>
public sealed class ApplicationUser : IdentityUser<Guid>
{
    /// <summary>True only for the shared demo account that judges use.</summary>
    public bool IsDemo { get; set; }

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
