using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Adapters.NConnect.Players;

/// <summary>
/// nConnect <c>PlayerInfo</c> (N-07, V-6, V-7, V-11), only the members the gateway reads. Every member is optional; an
/// absent boolean means false (D-37).
/// </summary>
internal sealed class NConnectPlayerInfo
{
    [JsonPropertyName("PlayerID")]
    public string? PlayerId { get; init; }

    [JsonPropertyName("PlayerProfile")]
    public NConnectPlayerProfile? PlayerProfile { get; init; }

    [JsonPropertyName("PlayerAccountBalance")]
    public NConnectAccountBalances? PlayerAccountBalance { get; init; }
}
