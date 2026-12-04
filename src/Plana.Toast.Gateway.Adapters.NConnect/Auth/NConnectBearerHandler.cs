using System.Net.Http.Headers;

namespace Plana.Toast.Gateway.Adapters.NConnect.Auth;

/// <summary>
/// Adds <c>Authorization: Bearer &lt;token&gt;</c> to nConnect API calls (nConnect API v1.8.4021, p. 17) from the
/// in-memory cache. Never fetches a token on the hot path (D-07): with no valid token it fails fast.
/// </summary>
internal sealed class NConnectBearerHandler(NConnectTokenCache cache) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (!cache.TryGetValid(out var token))
        {
            throw new NConnectAuthenticationException("No valid nConnect token is available.");
        }

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token!.Value);
        return base.SendAsync(request, cancellationToken);
    }
}
