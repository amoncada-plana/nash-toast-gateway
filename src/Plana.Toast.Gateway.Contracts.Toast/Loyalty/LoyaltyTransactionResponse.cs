using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// Response body for every loyalty transaction. HTTP 200 = ACCEPT, 400 = error status (T-08).
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>LoyaltyTransactionResponse</c>.
/// </summary>
public sealed record LoyaltyTransactionResponse
{
    /// <summary>Result of the transaction.</summary>
    [JsonPropertyName("transactionStatus")]
    public required LoyaltyTransactionStatus TransactionStatus { get; init; }

    /// <summary>LOYALTY_INQUIRE result.</summary>
    [JsonPropertyName("checkResponse")]
    public ResponseCheck? CheckResponse { get; init; }
}
