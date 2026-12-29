using System.Net;
using System.Net.Http.Headers;

namespace Plana.Toast.Gateway.Infrastructure.Toast;

/// <summary>Adds the Toast bearer token; after a 401 the token is dropped so the next call logs in again.</summary>
internal sealed class ToastBearerHandler(ToastTokenProvider tokens) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await tokens.GetTokenAsync(cancellationToken).ConfigureAwait(false);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            tokens.Invalidate(token);
        }

        return response;
    }
}
