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
    // Set once Gemini has rejected our thinking setting (e.g. a model that doesn't support it),
    // so later requests don't pay for a failed attempt first.
    private static volatile bool thinkingRejected;

    public async Task<string> GenerateJsonAsync(AiRequest request, CancellationToken cancellationToken = default)
    {
        var opts = options.Value;
        if (string.IsNullOrWhiteSpace(opts.ApiKey))
            throw new AiUnavailableException("The AI isn't set up yet. Add the Gemini API key with dotnet user-secrets.");

        var useThinking = !string.IsNullOrWhiteSpace(opts.ThinkingLevel) && !thinkingRejected;
        try
        {
            return await SendAsync(request, opts, useThinking, cancellationToken);
        }
        catch (ThinkingConfigRejectedException)
        {
            logger.LogWarning("Gemini rejected thinkingLevel '{Level}' for model {Model}; retrying without it", opts.ThinkingLevel, opts.Model);
            thinkingRejected = true;
            return await SendAsync(request, opts, includeThinking: false, cancellationToken);
        }
    }

    private sealed class ThinkingConfigRejectedException : Exception;

    private async Task<string> SendAsync(AiRequest request, GeminiOptions opts, bool includeThinking, CancellationToken cancellationToken)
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

        using var message = new HttpRequestMessage(HttpMethod.Post, $"models/{Uri.EscapeDataString(opts.Model)}:generateContent")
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
            throw new AiUnavailableException("Couldn't reach the AI service. Please try again.", ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("Gemini did not answer within {Seconds}s", opts.TimeoutSeconds);
            throw new AiUnavailableException("The AI took too long to answer. Please try again.", ex);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(cancellationToken);
                logger.LogWarning("Gemini returned {Status}: {Body}", (int)response.StatusCode, error);

                if (includeThinking && response.StatusCode == HttpStatusCode.BadRequest)
                    throw new ThinkingConfigRejectedException();

                throw new AiUnavailableException(response.StatusCode switch
                {
                    HttpStatusCode.TooManyRequests => "The AI is busy right now (free quota reached). Please try again in a minute.",
                    HttpStatusCode.BadRequest or HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized =>
                        "The AI rejected the request. Check the Gemini API key and model name.",
                    HttpStatusCode.NotFound => $"The AI model '{opts.Model}' was not found. Check the model name in appsettings.json.",
                    _ => "The AI service had a problem. Please try again.",
                });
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
