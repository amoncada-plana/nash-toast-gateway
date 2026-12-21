using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Adapters.NConnect.Players;

/// <summary>Player search result: a <c>PageResult</c> (V-6).</summary>
internal sealed class NConnectPlayerPage
{
    [JsonPropertyName("Items")]
    public IReadOnlyList<NConnectPlayerInfo>? Items { get; init; }
}
