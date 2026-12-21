using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Adapters.NConnect.Players;

/// <summary>nConnect <c>PlayerAccountBalance</c>: accounts and balances, joined by <c>AccountId</c> (N-09, V-11).</summary>
internal sealed class NConnectAccountBalances
{
    [JsonPropertyName("PlayerAccount")]
    public IReadOnlyList<NConnectPlayerAccount>? PlayerAccount { get; init; }

    [JsonPropertyName("PlayerBalance")]
    public IReadOnlyList<NConnectPlayerBalance>? PlayerBalance { get; init; }
}
