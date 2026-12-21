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

    [JsonPropertyName("PlayerActive")]
    public bool? PlayerActive { get; init; }

    [JsonPropertyName("PlayerPrivacy")]
    public bool? PlayerPrivacy { get; init; }

    [JsonPropertyName("PinProtected")]
    public bool? PinProtected { get; init; }
}
