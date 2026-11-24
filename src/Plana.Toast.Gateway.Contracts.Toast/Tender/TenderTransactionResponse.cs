using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Tender;

/// <summary>
/// Response body for every tender transaction. HTTP 200 = ACCEPT, 400 = error status (T-08).
/// Source: Toast Tender Integration API 0.1.0, schema <c>TenderTransactionResponse</c>.
/// </summary>
public sealed record TenderTransactionResponse
{
    /// <summary>Result of the transaction.</summary>
    [JsonPropertyName("transactionStatus")]
    public required TenderTransactionStatus TransactionStatus { get; init; }

    /// <summary>TENDER_SEARCH_CONFIG result.</summary>
    [JsonPropertyName("searchConfigResponse")]
    public TransactionResponseSearchConfig? SearchConfigResponse { get; init; }

    /// <summary>TENDER_SEARCH result.</summary>
    [JsonPropertyName("searchResponse")]
    public TransactionResponseSearch? SearchResponse { get; init; }

    /// <summary>TENDER_RETRIEVE_DISCOUNTS result.</summary>
    [JsonPropertyName("discountsResponse")]
    public TransactionResponseDiscounts? DiscountsResponse { get; init; }

    /// <summary>TENDER_RETRIEVE_PAYMENTS result.</summary>
    [JsonPropertyName("paymentsResponse")]
    public TransactionResponsePayments? PaymentsResponse { get; init; }

    /// <summary>TENDER_REDEEM result.</summary>
    [JsonPropertyName("redeemResponse")]
    public TransactionResponseRedeem? RedeemResponse { get; init; }

    /// <summary>Error details shown to the POS operator; staff text goes in <c>errorMessage</c> with ERROR_UNABLE_TO_PROCESS_REASON (T-11, D-22).</summary>
    [JsonPropertyName("errorDetails")]
    public IReadOnlyDictionary<string, string>? ErrorDetails { get; init; }
}
