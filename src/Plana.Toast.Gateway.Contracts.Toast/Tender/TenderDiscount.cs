using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Tender;

/// <summary>
/// A tender discount. Modelled only so the gateway can return an empty list (T-39); no discounts are offered.
/// Source: Toast Tender Integration API 0.1.0, schema <c>TenderDiscount</c>.
/// </summary>
public sealed record TenderDiscount
{
    /// <summary>Name displayed on the check.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>Provider identifier for this discount.</summary>
    [JsonPropertyName("identifier")]
    public string? Identifier { get; init; }

    /// <summary>Discount amount.</summary>
    [JsonPropertyName("amount")]
    public decimal? Amount { get; init; }

    /// <summary>Selection GUID for item-level discounts.</summary>
    [JsonPropertyName("selectionGuid")]
    public Guid? SelectionGuid { get; init; }

    /// <summary>GUID of the applied discount, when Toast applied it.</summary>
    [JsonPropertyName("appliedDiscountGuid")]
    public Guid? AppliedDiscountGuid { get; init; }
}
