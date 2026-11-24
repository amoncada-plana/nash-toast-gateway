namespace Plana.Toast.Gateway.Adapters.NConnect.Auth;

/// <summary>A bearer token and the instant it expires. <see cref="ToString"/> never reveals the value.</summary>
internal sealed record NConnectAccessToken(string Value, DateTimeOffset ExpiresAt)
{
    public override string ToString() => $"NConnectAccessToken(expires {ExpiresAt:O})";
}
