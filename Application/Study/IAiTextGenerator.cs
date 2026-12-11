namespace Application.Study;

/// <summary>
/// A request to the language model.
/// </summary>
/// <param name="SystemInstruction">Who the model is and the rules it must follow.</param>
/// <param name="UserMessage">The task, with the source material inside clear delimiters.</param>
/// <param name="ResponseSchemaJson">JSON schema the answer must match (structured output).</param>
/// <param name="Temperature">Low = more factual and consistent.</param>
/// <param name="MaxOutputTokens">Upper limit on answer length.</param>
public sealed record AiRequest(
    string SystemInstruction,
    string UserMessage,
    string ResponseSchemaJson,
    double Temperature = 0.2,
    int MaxOutputTokens = 1024);

/// <summary>Port to a text-generation model (Gemini today). Returns the model's JSON answer as text.</summary>
public interface IAiTextGenerator
{
    Task<string> GenerateJsonAsync(AiRequest request, CancellationToken cancellationToken = default);
}
