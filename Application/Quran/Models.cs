namespace Application.Quran;

/// <summary>Arabic verse text exactly as returned by the trusted source. Never generated or edited.</summary>
public sealed record VerseText(string VerseKey, string ArabicText);

/// <summary>A translation of one verse, always with the name of the translation it came from.</summary>
public sealed record VerseTranslation(string Text, string SourceName);

/// <summary>Tafsir for one verse. Html comes from the source and must be sanitised before display.</summary>
public sealed record VerseTafsir(string Html, string SourceName);

/// <summary>Everything the reader screen needs for one verse.</summary>
public sealed record VerseStudyDto(
    string VerseKey,
    string ArabicText,
    VerseTranslation? Translation,
    VerseTafsir? Tafsir);

/// <summary>One verse inside a passage (no tafsir, to keep passages light).</summary>
public sealed record PassageVerseDto(
    string VerseKey,
    int Surah,
    int Verse,
    string ArabicText,
    VerseTranslation? Translation);

/// <summary>A translation the content source offers, e.g. id 20 = Saheeh International.</summary>
public sealed record TranslationResource(int Id, string Name, string? AuthorName, string LanguageName);
