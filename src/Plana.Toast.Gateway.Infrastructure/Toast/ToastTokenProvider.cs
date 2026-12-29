using System.Net.Http.Json;

using Microsoft.Extensions.Options;

namespace Plana.Toast.Gateway.Infrastructure.Toast;

/// <summary>
/// Logs in to Toast (<c>POST authentication/v1/authentication/login</c>, T-58) and keeps the token until shortly before it
/// expires. Used only by background jobs, never on the Toast request path.
/// </summary>
internal sealed class ToastTokenProvider(IHttpClientFactory httpClients, IOptions<ToastApiOptions> options, TimeProvider clock) : IDisposable
{
    public const string HttpClientName = "toast-auth";

    private readonly SemaphoreSlim _gate = new(1, 1);
    private ToastAccessToken? _token;

    public async Task<string> GetTokenAsync(CancellationToken cancellationToken)
    {
        if (IsUsable(_token))
        {
            return _token!.Value;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!IsUsable(_token))
            {
                _token = await LoginAsync(cancellationToken).ConfigureAwait(false);
            }

            return _token!.Value;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Drops the token after Toast refused it (401), so the next call logs in again.</summary>
    public void Invalidate(string token)
    {
        var current = _token;
        if (current is not null && current.Value == token)
        {
            Interlocked.CompareExchange(ref _token, null, current);
        }
    }

    public void Dispose() => _gate.Dispose();

    private bool IsUsable(ToastAccessToken? token) =>
        token is not null && clock.GetUtcNow() < token.ExpiresAt - options.Value.RenewBeforeExpiry;

    private async Task<ToastAccessToken> LoginAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var http = httpClients.CreateClient(HttpClientName);
        var body = new ToastLoginRequest(settings.ClientId, settings.ClientSecret, ToastLoginRequest.MachineClient);
        var requestedAt = clock.GetUtcNow();

        using var response = await http.PostAsJsonAsync(
            "authentication/v1/authentication/login", body, ToastApiJsonContext.Default.ToastLoginRequest, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new ToastAuthenticationException($"Toast login failed with HTTP {(int)response.StatusCode}.");
        }

        var answer = await response.Content.ReadFromJsonAsync(ToastApiJsonContext.Default.ToastLoginResponse, cancellationToken).ConfigureAwait(false);
        if (string.IsNullOrEmpty(answer?.Token?.AccessToken) || answer.Token.ExpiresIn is not > 0
            || !string.Equals(answer.Token.TokenType, "Bearer", StringComparison.OrdinalIgnoreCase))
        {
            throw new ToastAuthenticationException("Toast login answer has no Bearer accessToken or no positive expiresIn.");
        }

        // Measured from when the request was sent, so network time never extends the token's life.
        return new ToastAccessToken(answer.Token.AccessToken, requestedAt.AddSeconds(answer.Token.ExpiresIn.Value));
    }
}
