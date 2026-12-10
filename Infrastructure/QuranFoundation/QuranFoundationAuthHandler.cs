using System.Net;
using Microsoft.Extensions.Options;

namespace Infrastructure.QuranFoundation;

/// <summary>
/// Adds x-auth-token and x-client-id to every Content API request.
/// If the API answers 401, it fetches a fresh token and retries once.
/// </summary>
public sealed class QuranFoundationAuthHandler(
    QuranFoundationTokenProvider tokenProvider,
    IOptions<QuranFoundationOptions> options) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        await AddHeadersAsync(request, cancellationToken);
        var response = await base.SendAsync(request, cancellationToken);

        if (response.StatusCode != HttpStatusCode.Unauthorized || request.Method != HttpMethod.Get)
            return response;

        // Token rejected: get a new one and retry once with a fresh copy of the request.
        response.Dispose();
        tokenProvider.Invalidate();

        using var retry = new HttpRequestMessage(request.Method, request.RequestUri);
        await AddHeadersAsync(retry, cancellationToken);
        return await base.SendAsync(retry, cancellationToken);
    }

    private async Task AddHeadersAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await tokenProvider.GetTokenAsync(cancellationToken);
        request.Headers.Remove("x-auth-token");
        request.Headers.Remove("x-client-id");
        request.Headers.Add("x-auth-token", token);
        request.Headers.Add("x-client-id", options.Value.ClientId);
    }
}