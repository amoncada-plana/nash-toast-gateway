using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// Request body Toast sends to the loyalty endpoint. Only LOYALTY_INQUIRE data is modelled in Phase 0.
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>LoyaltyTransaction</c>.
/// </summary>
public sealed record LoyaltyTransaction
{
    /// <summary>Duplicate of the Toast-Transaction-Type header.</summary>
    [JsonPropertyName("toastTransactionType")]
    public LoyaltyTransactionType? ToastTransactionType { get; init; }

    /// <summary>Check data for LOYALTY_INQUIRE / REDEEM / ACCRUE.</summary>
    [JsonPropertyName("checkTransactionInformation")]
    public TransactionInformationCheck? CheckTransactionInformation { get; init; }
}
