using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// Request body Toast sends to the loyalty endpoint. Which member is present depends on the transaction type.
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

    /// <summary>Data for LOYALTY_SEARCH.</summary>
    [JsonPropertyName("searchTransactionInformation")]
    public TransactionInformationSearch? SearchTransactionInformation { get; init; }

    /// <summary>Data for LOYALTY_SIGNUP.</summary>
    [JsonPropertyName("signupTransactionInformation")]
    public TransactionInformationSignup? SignupTransactionInformation { get; init; }

    /// <summary>Data for LOYALTY_REVERSE.</summary>
    [JsonPropertyName("reverseTransactionInformation")]
    public TransactionInformationReverse? ReverseTransactionInformation { get; init; }

    /// <summary>Data for LOYALTY_TRANSFER.</summary>
    [JsonPropertyName("transferTransactionInformation")]
    public TransactionInformationTransfer? TransferTransactionInformation { get; init; }
}
