using System.Text.Json.Serialization;

namespace Infrastructure.QuranFoundation;

// Shapes of the Quran Foundation JSON responses. Internal: nothing outside Infrastructure sees these.

internal sealed record VerseByKeyResponse(
    [property: JsonPropertyName("verse")] QfVerse? Verse);

internal sealed record QfVerse(
    [property: JsonPropertyName("verse_key")] string VerseKey,
    [property: JsonPropertyName("verse_number")] int VerseNumber,
    [property: JsonPropertyName("text_uthmani")] string? TextUthmani,
    [property: JsonPropertyName("translations")] List<QfTranslation>? Translations);

internal sealed record QfTranslation(
    [property: JsonPropertyName("resource_id")] int ResourceId,
    [property: JsonPropertyName("resource_name")] string? ResourceName,
    [property: JsonPropertyName("text")] string? Text);

internal sealed record TafsirByAyahResponse(
    [property: JsonPropertyName("tafsir")] QfTafsir? Tafsir);

internal sealed record QfTafsir(
    [property: JsonPropertyName("resource_name")] string? ResourceName,
    [property: JsonPropertyName("text")] string? Text);
    

internal sealed record TranslationResourcesResponse(
    [property: JsonPropertyName("translations")] List<QfTranslationResource>? Translations);

internal sealed record QfTranslationResource(
    [property: JsonPropertyName("id")] int Id,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("author_name")] string? AuthorName,
    [property: JsonPropertyName("language_name")] string? LanguageName);    
internal sealed record ChapterVersesResponse(
    [property: JsonPropertyName("verses")] List<QfVerse>? Verses);
