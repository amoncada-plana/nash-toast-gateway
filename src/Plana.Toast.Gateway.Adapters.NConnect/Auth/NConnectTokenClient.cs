using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;

using Microsoft.Extensions.Options;

namespace Plana.Toast.Gateway.Adapters.NConnect.Auth;

/// <summary>
/// Requests an access token (nConnect API v1.8.4021, p. 17): <c>POST</c> to the authorization endpoint with
/// <c>Authorization: Basic base64(clientId:clientSecret)</c> and form body
/// <c>grant_type=password&amp;username=…&amp;password=…&amp;scope=…</c>. Called only by the background renewal service.
/// </summary>
internal sealed class NConnectTokenClient(HttpClient httpClient, IOptions<NConnectOptions> options, TimeProvider timeProvider)
{
    public async Task<NConnectAccessToken> RequestTokenAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        using var request = new HttpRequestMessage(HttpMethod.Post, settings.TokenEndpoint);

        var basic = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{settings.ClientId}:{settings.ClientSecret}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", basic);
        request.Content = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("grant_type", "password"),
            new KeyValuePair<string, string>("username", settings.Username),
            new KeyValuePair<string, string>("password", settings.Password),
            new KeyValuePair<string, string>("scope", settings.Scope),
        ]);

        var requestedAt = timeProvider.GetUtcNow();
        using var response = await httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);

        if (!response.IsSuccessStatusCode)
        {
            throw new NConnectAuthenticationException($"nConnect token request failed with HTTP {(int)response.StatusCode}.");
        }

        var body = await response.Content
            .ReadFromJsonAsync(NConnectAuthJsonContext.Default.NConnectTokenResponse, cancellationToken)
            .ConfigureAwait(false);

        if (string.IsNullOrEmpty(body?.AccessToken) || body.ExpiresIn is not > 0)
        {
            throw new NConnectAuthenticationException("nConnect token response has no access_token or no positive expires_in.");
        }

        // Expiry is measured from when the request was sent, so network time never extends the token's life.
        return new NConnectAccessToken(body.AccessToken, requestedAt.AddSeconds(body.ExpiresIn.Value));
    }
}
