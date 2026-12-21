using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Adapters.NConnect.Players;

/// <summary>nConnect <c>PlayerStop</c> (N-08). Any entry bars the player (UC-01), whatever <c>StopActive</c> says.</summary>
internal sealed class NConnectPlayerStop
{
    [JsonPropertyName("StopActive")]
    public bool? StopActive { get; init; }
}
