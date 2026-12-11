namespace Infrastructure.Gemini;

public sealed class GeminiOptions
{
    public const string SectionName = "Gemini";

    /// <summary>Secret. Set with dotnet user-secrets, never in appsettings.json.</summary>
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>
    /// Model name from Google AI Studio. "gemini-flash-latest" always points to the current
    /// Flash model, which is available on the free tier.
    /// </summary>
    public string Model { get; set; } = "gemini-flash-latest";

    public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta/";

    public int TimeoutSeconds { get; set; } = 40;
}
