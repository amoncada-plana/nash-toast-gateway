using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Adapters.NConnect.Postings;

/// <summary>
/// A transaction as nConnect returns it on reads (V-14, samples/playerinfo-transactions-reads.sandbox.json), only the
/// members the gateway reads. <c>Amount</c> is signed on reads.
/// </summary>
internal sealed class NConnectTransaction
{
    [JsonPropertyName("TransactionId")]
    public string? TransactionId { get; init; }

    [JsonPropertyName("TransactionType")]
    public string? TransactionType { get; init; }

    [JsonPropertyName("ExternalTransactionId")]
    public string? ExternalTransactionId { get; init; }

    [JsonPropertyName("Amount")]
    public decimal? Amount { get; init; }

    /// <summary>When it was posted, in nConnect server local time without an offset (V-14).</summary>
    [JsonPropertyName("CreateDateTime")]
    public DateTime? CreateDateTime { get; init; }
}
