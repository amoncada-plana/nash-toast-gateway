using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Adapters.NConnect.Postings;

/// <summary>
/// Body of <c>POST PlayerInfo/{playerId}/Transactions?isidempotent=true</c>: the members of the Swagger <c>Transaction</c>
/// model the gateway sends (N-12, V-13). <c>GamingDate</c> and <c>LocationId</c> are not sent (O-37, O-13).
/// </summary>
internal sealed class NConnectTransactionRequest
{
    [JsonPropertyName("AccountId")]
    public required string AccountId { get; init; }

    [JsonPropertyName("AccountType")]
    public required string AccountType { get; init; }

    [JsonPropertyName("TransactionType")]
    public required string TransactionType { get; init; }

    /// <summary>At most 20 characters (D-05).</summary>
    [JsonPropertyName("ExternalTransactionId")]
    public required string ExternalTransactionId { get; init; }

    /// <summary>Always positive; the transaction type says whether it debits or credits (V-13). JSON number.</summary>
    [JsonPropertyName("Amount")]
    public required decimal Amount { get; init; }

    /// <summary>Required, at most 1,024 characters (N-12).</summary>
    [JsonPropertyName("Comment")]
    public required string Comment { get; init; }

    /// <summary>Credits only: the debit being returned (V-13).</summary>
    [JsonPropertyName("ReferenceTransactionId")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ReferenceTransactionId { get; init; }
}
