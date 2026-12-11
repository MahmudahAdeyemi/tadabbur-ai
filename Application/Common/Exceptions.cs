namespace Application.Common;

/// <summary>The request asked for something that doesn't exist (becomes HTTP 404).</summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>The request was not valid (becomes HTTP 400).</summary>
public sealed class ValidationException(string message) : Exception(message);

/// <summary>The AI service could not be used right now (becomes HTTP 503).</summary>
public sealed class AiUnavailableException(string message, Exception? inner = null) : Exception(message, inner);
