using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Adapters.NConnect.Players;

/// <summary>nConnect <c>PlayerBalance</c> (N-09, V-11). <c>AccountAvailability</c> is not returned by the sandbox.</summary>
internal sealed class NConnectPlayerBalance
{
    [JsonPropertyName("AccountId")]
    public string? AccountId { get; init; }

    [JsonPropertyName("AccountFrozen")]
    public bool? AccountFrozen { get; init; }

    [JsonPropertyName("AccountFrozenDate")]
    public DateTime? AccountFrozenDate { get; init; }

    [JsonPropertyName("AccountBalance")]
    public decimal? AccountBalance { get; init; }
}
