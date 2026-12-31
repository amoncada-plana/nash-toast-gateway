using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Adapters.NConnect.Postings;

/// <summary>
/// One page of an account's transactions (V-14, samples/playerinfo-transactions-reads.sandbox.json): newest first; the next
/// page is <c>NextPageLink</c>, which ends in <c>?$skip=&lt;last TransactionId&gt;</c>.
/// </summary>
internal sealed class NConnectTransactionPage
{
    [JsonPropertyName("Items")]
    public IReadOnlyList<NConnectTransaction>? Items { get; init; }

    [JsonPropertyName("NextPageLink")]
    public string? NextPageLink { get; init; }
}
