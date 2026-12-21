using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Adapters.NConnect.Players;

/// <summary>nConnect <c>PlayerCard</c> (N-08, V-8). <see cref="Track1"/> is card swipe data: never log, store or return it.</summary>
internal sealed class NConnectPlayerCard
{
    [JsonPropertyName("Track1")]
    public string? Track1 { get; init; }

    [JsonPropertyName("IdActive")]
    public bool? IdActive { get; init; }

    [JsonPropertyName("IdLost")]
    public bool? IdLost { get; init; }

    /// <summary>Gaming date the card expires on (N-08).</summary>
    [JsonPropertyName("IdExpiry")]
    public DateTime? IdExpiry { get; init; }

    [JsonPropertyName("PinProtected")]
    public bool? PinProtected { get; init; }
}
