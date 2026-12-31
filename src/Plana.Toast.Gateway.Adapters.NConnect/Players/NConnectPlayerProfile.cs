using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Adapters.NConnect.Players;

/// <summary>nConnect <c>PlayerProfile</c> (N-07, N-08).</summary>
internal sealed class NConnectPlayerProfile
{
    [JsonPropertyName("FirstName")]
    public string? FirstName { get; init; }

    [JsonPropertyName("LastName1")]
    public string? LastName1 { get; init; }

    [JsonPropertyName("PreferredName")]
    public string? PreferredName { get; init; }

    /// <summary>Club rank name, e.g. <c>Evergreen</c> (V-6, V-11), for the rank limits (D-49).</summary>
    [JsonPropertyName("RankName")]
    public string? RankName { get; init; }

    [JsonPropertyName("PlayerActive")]
    public bool? PlayerActive { get; init; }

    [JsonPropertyName("PlayerPrivacy")]
    public bool? PlayerPrivacy { get; init; }

    [JsonPropertyName("PinProtected")]
    public bool? PinProtected { get; init; }
}
