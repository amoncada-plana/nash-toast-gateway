using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Tender;

/// <summary>
/// Request body Toast sends to the tender endpoint. Only the member for the current Toast-Transaction-Type is present.
/// Source: Toast Tender Integration API 0.1.0, schema <c>TenderTransaction</c>.
/// </summary>
public sealed record TenderTransaction
{
    /// <summary>TENDER_SEARCH data.</summary>
    [JsonPropertyName("searchTransactionInformation")]
    public TransactionInformationSearch? SearchTransactionInformation { get; init; }

    /// <summary>TENDER_RETRIEVE_DISCOUNTS data.</summary>
    [JsonPropertyName("discountsTransactionInformation")]
    public TransactionInformationDiscounts? DiscountsTransactionInformation { get; init; }

    /// <summary>TENDER_RETRIEVE_PAYMENTS data.</summary>
    [JsonPropertyName("paymentsTransactionInformation")]
    public TransactionInformationPayments? PaymentsTransactionInformation { get; init; }

    /// <summary>TENDER_REDEEM data.</summary>
    [JsonPropertyName("redeemTransactionInformation")]
    public TransactionInformationRedeem? RedeemTransactionInformation { get; init; }
}
