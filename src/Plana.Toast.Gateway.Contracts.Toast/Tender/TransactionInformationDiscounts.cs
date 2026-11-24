using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Tender;

/// <summary>
/// TENDER_RETRIEVE_DISCOUNTS request data (T-39). The gateway offers no discounts.
/// Source: Toast Tender Integration API 0.1.0, schema <c>TransactionInformationDiscounts</c>.
/// </summary>
public sealed record TransactionInformationDiscounts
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

    /// <summary>The check used to calculate discounts and payments.</summary>
    [JsonPropertyName("check")]
    public Check? Check { get; init; }

    /// <summary>Total amount that can be discounted on the check.</summary>
    [JsonPropertyName("totalDiscountable")]
    public decimal? TotalDiscountable { get; init; }
}
