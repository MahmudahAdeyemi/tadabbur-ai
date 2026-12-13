using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Application.Common;
using Application.Study;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Gemini;

/// <summary>Implements IAiTextGenerator with the Gemini API (generateContent, JSON output).</summary>
public sealed class GeminiTextGenerator(
    HttpClient httpClient,
    IOptions<GeminiOptions> options,
    ILogger<GeminiTextGenerator> logger) : IAiTextGenerator
{
    // Models that have rejected our thinking setting, so later requests to them skip it.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> ThinkingRejected = new();

    public async Task<string> GenerateJsonAsync(AiRequest request, CancellationToken cancellationToken = default)
    {
        var opts = options.Value;
        if (string.IsNullOrWhiteSpace(opts.ApiKey))
            throw new AiUnavailableException("The AI isn't set up yet. Add the Gemini API key with dotnet user-secrets.");

        try
        {
            return await TryModelAsync(request, opts, opts.Model, cancellationToken);
        }
        catch (ModelUnavailableException ex) when (HasFallback(opts))
        {
            // The main model is overloaded, over quota or too slow: try the backup model once.
            logger.LogWarning("Gemini model {Model} failed ({Reason}); trying {Fallback}", opts.Model, ex.Message, opts.FallbackModel);
            try
            {
                return await TryModelAsync(request, opts, opts.FallbackModel!, cancellationToken);
            }
            catch (ModelUnavailableException fallbackEx)
            {
                throw new AiUnavailableException(fallbackEx.Message, fallbackEx);
            }
        }
        catch (ModelUnavailableException ex)
        {
            throw new AiUnavailableException(ex.Message, ex);
        }
    }

    private static bool HasFallback(GeminiOptions opts) =>
        !string.IsNullOrWhiteSpace(opts.FallbackModel) && !string.Equals(opts.FallbackModel, opts.Model, StringComparison.OrdinalIgnoreCase);

    private async Task<string> TryModelAsync(AiRequest request, GeminiOptions opts, string model, CancellationToken cancellationToken)
    {
        var useThinking = !string.IsNullOrWhiteSpace(opts.ThinkingLevel) && !ThinkingRejected.ContainsKey(model);
        try
        {
            return await SendAsync(request, opts, model, useThinking, cancellationToken);
        }
        catch (ThinkingConfigRejectedException)
        {
            logger.LogWarning("Gemini rejected thinkingLevel '{Level}' for model {Model}; retrying without it", opts.ThinkingLevel, model);
            ThinkingRejected[model] = true;
            return await SendAsync(request, opts, model, includeThinking: false, cancellationToken);
        }
    }

    private sealed class ThinkingConfigRejectedException : Exception;

    /// <summary>A failure worth trying another model for: overloaded, over quota, too slow or unreachable.</summary>
    private sealed class ModelUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

    private async Task<string> SendAsync(AiRequest request, GeminiOptions opts, string model, bool includeThinking, CancellationToken cancellationToken)
    {
        var body = new JsonObject
        {
            ["systemInstruction"] = new JsonObject
            {
                ["parts"] = new JsonArray(new JsonObject { ["text"] = request.SystemInstruction }),
            },
            ["contents"] = new JsonArray(new JsonObject
            {
                ["role"] = "user",
                ["parts"] = new JsonArray(new JsonObject { ["text"] = request.UserMessage }),
            }),
            ["generationConfig"] = new JsonObject
            {
                ["temperature"] = request.Temperature,
                ["maxOutputTokens"] = request.MaxOutputTokens,
                ["responseMimeType"] = "application/json",
                ["responseSchema"] = JsonNode.Parse(request.ResponseSchemaJson),
            },
        };

        if (includeThinking)
        {
            // The REST API expects the enum name, e.g. "MINIMAL".
            body["generationConfig"]!["thinkingConfig"] = new JsonObject { ["thinkingLevel"] = opts.ThinkingLevel!.Trim().ToUpperInvariant() };
        }

        using var message = new HttpRequestMessage(HttpMethod.Post, $"models/{Uri.EscapeDataString(model)}:generateContent")
        {
            // Sent as a complete string (with Content-Length), not streamed in chunks.
            Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        message.Headers.Add("x-goog-api-key", opts.ApiKey);

        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(message, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new ModelUnavailableException("Couldn't reach the AI service. Please try again.", ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Gemini model {Model} did not answer within {Seconds}s", model, opts.TimeoutSeconds);
            throw new ModelUnavailableException("The AI took too long to answer. Please try again.", ex);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(cancellationToken);
                logger.LogWarning("Gemini model {Model} returned {Status}: {Body}", model, (int)response.StatusCode, error);

                if (includeThinking && response.StatusCode == HttpStatusCode.BadRequest)
                    throw new ThinkingConfigRejectedException();

                throw response.StatusCode switch
                {
                    HttpStatusCode.TooManyRequests =>
                        new ModelUnavailableException("The AI is busy right now (free quota reached). Please try again in a minute."),
                    HttpStatusCode.BadRequest or HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized =>
                        new AiUnavailableException("The AI rejected the request. Check the Gemini API key and model name."),
                    // A missing model is worth trying the backup for too.
                    HttpStatusCode.NotFound => new ModelUnavailableException($"The AI model '{model}' was not found. Check the model name."),
                    _ => new ModelUnavailableException("The AI service is busy right now. Please try again in a moment."),
                };
            }

            var result = await response.Content.ReadFromJsonAsync<GenerateContentResponse>(cancellationToken);
            var candidate = result?.Candidates?.FirstOrDefault();
            var text = string.Concat(candidate?.Content?.Parts?.Select(p => p.Text) ?? []);

            if (string.IsNullOrWhiteSpace(text))
            {
                logger.LogWarning("Gemini returned no text (finish reason: {Reason})", candidate?.FinishReason);
                throw new AiUnavailableException(candidate?.FinishReason switch
                {
                    "SAFETY" => "The AI couldn't answer this one. Please try rephrasing.",
                    "MAX_TOKENS" => "The AI's answer was too long and got cut off. Please try again.",
                    _ => "The AI returned an empty answer. Please try again.",
                });
            }

            return text;
        }
    }

    private sealed record GenerateContentResponse(
        [property: JsonPropertyName("candidates")] List<Candidate>? Candidates);

    private sealed record Candidate(
        [property: JsonPropertyName("content")] Content? Content,
        [property: JsonPropertyName("finishReason")] string? FinishReason);

    private sealed record Content(
        [property: JsonPropertyName("parts")] List<Part>? Parts);

    private sealed record Part(
        [property: JsonPropertyName("text")] string? Text);
}
