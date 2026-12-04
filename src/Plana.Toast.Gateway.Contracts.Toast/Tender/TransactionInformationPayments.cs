using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Tender;

/// <summary>
/// TENDER_RETRIEVE_PAYMENTS request data.
/// Source: Toast Tender Integration API 0.1.0, schema <c>TransactionInformationPayments</c>.
/// </summary>
public sealed record TransactionInformationPayments
{
    /// <summary>Opaque tender identifier returned by TENDER_SEARCH.</summary>
    [JsonPropertyName("tenderIdentifier")]
    public string? TenderIdentifier { get; init; }

    /// <summary>Account associated with the tender identifier.</summary>
    [JsonPropertyName("accountInfo")]
    public AccountInfo? AccountInfo { get; init; }

    /// <summary>Amount of the requested tender. If not present, the remaining balance of the check is requested (see spec).</summary>
    [JsonPropertyName("amount")]
    public decimal? Amount { get; init; }

    /// <summary>Requested gratuity in addition to the payment amount.</summary>
    [JsonPropertyName("tipAmount")]
    public decimal? TipAmount { get; init; }

    /// <summary>GUID of the order this check belongs to.</summary>
    [JsonPropertyName("orderGuid")]
    public Guid? OrderGuid { get; init; }

    /// <summary>The check used to calculate discounts and payments.</summary>
    [JsonPropertyName("check")]
    public Check? Check { get; init; }
}
