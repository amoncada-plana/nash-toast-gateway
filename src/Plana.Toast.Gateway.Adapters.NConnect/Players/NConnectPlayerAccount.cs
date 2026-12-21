using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Adapters.NConnect.Players;

/// <summary>nConnect <c>PlayerAccount</c> (N-09).</summary>
internal sealed class NConnectPlayerAccount
{
    [JsonPropertyName("AccountId")]
    public string? AccountId { get; init; }

    [JsonPropertyName("AccountType")]
    public string? AccountType { get; init; }

    [JsonPropertyName("PinProtected")]
    public bool? PinProtected { get; init; }
}
