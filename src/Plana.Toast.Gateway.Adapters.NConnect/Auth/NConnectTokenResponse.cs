using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Adapters.NConnect.Auth;

/// <summary>Token endpoint response (nConnect API v1.8.4021, p. 17). No refresh token is issued.</summary>
internal sealed record NConnectTokenResponse
{
    [JsonPropertyName("access_token")]
    public string? AccessToken { get; init; }

    [JsonPropertyName("token_type")]
    public string? TokenType { get; init; }

    [JsonPropertyName("expires_in")]
    public int? ExpiresIn { get; init; }
}
