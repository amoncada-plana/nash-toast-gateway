using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// Response body for every loyalty transaction. HTTP 200 = ACCEPT, 400 = error status (T-08).
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>LoyaltyTransactionResponse</c>. <c>signupResponse</c> and
/// <c>transferResponse</c> are not modelled: the gateway declines both types (D-20, D-22).
/// </summary>
public sealed record LoyaltyTransactionResponse
{
    /// <summary>Result of the transaction.</summary>
    [JsonPropertyName("transactionStatus")]
    public required LoyaltyTransactionStatus TransactionStatus { get; init; }

    /// <summary>LOYALTY_INQUIRE / REDEEM / ACCRUE result.</summary>
    [JsonPropertyName("checkResponse")]
    public ResponseCheck? CheckResponse { get; init; }

    /// <summary>LOYALTY_SEARCH result.</summary>
    [JsonPropertyName("searchResponse")]
    public ResponseSearch? SearchResponse { get; init; }
}
