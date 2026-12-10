using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Serialization;
using Application.Quran;
using Microsoft.Extensions.Options;

namespace Infrastructure.QuranFoundation;

/// <summary>
/// Gets an OAuth2 client-credentials token and keeps it in memory until shortly before it expires.
/// Registered as a singleton so the whole app shares one token.
/// </summary>
public sealed class QuranFoundationTokenProvider(
    IHttpClientFactory httpClientFactory,
    IOptions<QuranFoundationOptions> options)
{
    public const string AuthClientName = "QuranFoundationAuth";
    private static readonly TimeSpan RefreshMargin = TimeSpan.FromSeconds(60);

    private readonly SemaphoreSlim _lock = new(1, 1);
    private string? _token;
    private DateTimeOffset _expiresAt = DateTimeOffset.MinValue;

    public async Task<string> GetTokenAsync(CancellationToken cancellationToken = default)
    {
        if (_token is not null && DateTimeOffset.UtcNow < _expiresAt) return _token;

        await _lock.WaitAsync(cancellationToken);
        try
        {
            // Another request may have refreshed it while we waited.
            if (_token is not null && DateTimeOffset.UtcNow < _expiresAt) return _token;

            var opts = options.Value;
            if (string.IsNullOrWhiteSpace(opts.ClientId) || string.IsNullOrWhiteSpace(opts.ClientSecret))
                throw new QuranContentUnavailableException(
                    "Quran Foundation credentials are missing. Set QuranFoundation:ClientId and QuranFoundation:ClientSecret with dotnet user-secrets.");

            var client = httpClientFactory.CreateClient(AuthClientName);
            using var request = new HttpRequestMessage(HttpMethod.Post, "oauth2/token");
            var basic = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{opts.ClientId}:{opts.ClientSecret}"));
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", basic);
            request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["scope"] = opts.Scope
            });

            HttpResponseMessage response;
            try
            {
                response = await client.SendAsync(request, cancellationToken);
            }
            catch (HttpRequestException ex)
            {
                throw new QuranContentUnavailableException("Could not reach the Quran Foundation auth server.", ex);
            }

            using (response)
            {
                if (!response.IsSuccessStatusCode)
                {
                    var body = await response.Content.ReadAsStringAsync(cancellationToken);
                    throw new QuranContentUnavailableException(
                        $"Quran Foundation token request failed ({(int)response.StatusCode}): {body}");
                }

                var token = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken)
                            ?? throw new QuranContentUnavailableException("Empty token response from Quran Foundation.");

                _token = token.AccessToken;
                _expiresAt = DateTimeOffset.UtcNow.AddSeconds(token.ExpiresIn) - RefreshMargin;
                return _token;
            }
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>Forget the cached token, e.g. after a 401, so the next call fetches a new one.</summary>
    public void Invalidate()
    {
        _token = null;
        _expiresAt = DateTimeOffset.MinValue;
    }

    private sealed record TokenResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("expires_in")] int ExpiresIn);
}