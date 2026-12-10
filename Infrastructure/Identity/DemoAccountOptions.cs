namespace Infrastructure.Identity;

public sealed class DemoAccountOptions
{
    public const string SectionName = "DemoAccount";

    /// <summary>Email of the shared demo account. It is created automatically on startup.</summary>
    public string Email { get; set; } = "demo@tadabbur.app";
}
