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

    /// <summary>
    /// How much the model "thinks" before answering (Gemini 3+: minimal, low, medium or high).
    /// Our answers are grounded summaries of text we provide, so minimal thinking is enough and
    /// keeps answers fast. Leave empty to use the model's default (e.g. for Gemini 2.5 models).
    /// </summary>
    public string? ThinkingLevel { get; set; } = "minimal";

    public int TimeoutSeconds { get; set; } = 75;
}
