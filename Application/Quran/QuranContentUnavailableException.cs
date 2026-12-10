namespace Application.Quran;

/// <summary>Thrown when the Quran content source cannot be reached or returns an error.</summary>
public sealed class QuranContentUnavailableException(string message, Exception? inner = null)
    : Exception(message, inner);