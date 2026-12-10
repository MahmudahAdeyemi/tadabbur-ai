namespace Infrastructure.QuranFoundation;

public sealed class QuranFoundationOptions
{
    public const string SectionName = "QuranFoundation";

    /// <summary>prelive: https://prelive-oauth2.quran.foundation  production: https://oauth2.quran.foundation</summary>
    public string AuthBaseUrl { get; set; } = "https://prelive-oauth2.quran.foundation";

    /// <summary>prelive: https://apis-prelive.quran.foundation  production: https://apis.quran.foundation</summary>
    public string ApiBaseUrl { get; set; } = "https://apis-prelive.quran.foundation";

    /// <summary>Secret. Set with dotnet user-secrets, never in appsettings.json.</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>Secret. Set with dotnet user-secrets, never in appsettings.json.</summary>
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>Space-separated scopes, exactly as approved for your app in the Developer Console.</summary>
    public string Scope { get; set; } = "content.quran.read";

    /// <summary>Translation resource id (see /resources/translations).</summary>
    public int TranslationId { get; set; } = 20;

    /// <summary>Tafsir resource id (see /resources/tafsirs). 169 = Tafsir Ibn Kathir (English).</summary>
    public int TafsirId { get; set; } = 169;
    /// <summary>Display name for the translation above. Must match TranslationId.</summary>
    public string TranslationName { get; set; } = "M.A.S. Abdel Haleem";
}