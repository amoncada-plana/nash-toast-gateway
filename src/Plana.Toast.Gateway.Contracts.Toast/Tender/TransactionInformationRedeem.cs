using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Tender;

/// <summary>
/// TENDER_REDEEM request data.
/// Source: Toast Tender Integration API 0.1.0, schema <c>TransactionInformationRedeem</c>.
/// </summary>
public sealed record TransactionInformationRedeem
{
    /// <summary>Opaque tender identifier returned by TENDER_SEARCH.</summary>
    [JsonPropertyName("tenderIdentifier")]
    public string? TenderIdentifier { get; init; }

    /// <summary>Account associated with the tender identifier.</summary>
    [JsonPropertyName("accountInfo")]
    public AccountInfo? AccountInfo { get; init; }

    /// <summary>GUID of the order this check belongs to.</summary>
    [JsonPropertyName("orderGuid")]
    public Guid? OrderGuid { get; init; }

    /// <summary>The check the payments apply to.</summary>
    [JsonPropertyName("check")]
    public Check? Check { get; init; }

    /// <summary>Payments from the previous TENDER_RETRIEVE_PAYMENTS that were applied to the check. A non-zero tipAmount is ignored (T-19, D-12).</summary>
    [JsonPropertyName("tenderPaymentsApplied")]
    public IReadOnlyList<TenderPayment>? TenderPaymentsApplied { get; init; }

    /// <summary>Revenue center the order was placed in, when configured.</summary>
    [JsonPropertyName("revenueCenter")]
    public RevenueCenter? RevenueCenter { get; init; }
}
