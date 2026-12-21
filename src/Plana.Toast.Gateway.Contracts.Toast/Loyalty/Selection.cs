using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// An item or modifier on the check (T-54). Only the members the gateway needs are modelled.
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>Selection</c>.
/// </summary>
public sealed record Selection
{
    /// <summary>GUID maintained by Toast.</summary>
    [JsonPropertyName("guid")]
    public string? Guid { get; init; }

    /// <summary>The menu item.</summary>
    [JsonPropertyName("item")]
    public ConfigReference? Item { get; init; }

    /// <summary>The menu group the item was selected from.</summary>
    [JsonPropertyName("itemGroup")]
    public ConfigReference? ItemGroup { get; init; }

    /// <summary>Quantity ordered; decimal for items sold by weight.</summary>
    [JsonPropertyName("quantity")]
    public decimal? Quantity { get; init; }

    /// <summary>E.g. OPEN_ITEM or HOUSE_ACCOUNT_PAY_BALANCE. Text, so a new value is not an error.</summary>
    [JsonPropertyName("selectionType")]
    public string? SelectionType { get; init; }

    /// <summary>Deferred revenue, e.g. a gift card sale.</summary>
    [JsonPropertyName("deferred")]
    public bool? Deferred { get; init; }

    /// <summary>Gross price, without tax (USD).</summary>
    [JsonPropertyName("preDiscountPrice")]
    public decimal? PreDiscountPrice { get; init; }

    /// <summary>
    /// Net price (USD), already reduced by discounts, also those at check level. So it includes the effect of our own
    /// applied offers: add them back before calculating an offer again.
    /// </summary>
    [JsonPropertyName("price")]
    public decimal? Price { get; init; }

    /// <summary>Tax of this selection (USD).</summary>
    [JsonPropertyName("tax")]
    public decimal? Tax { get; init; }

    /// <summary>INCLUDED, NOT_INCLUDED or INHERITED: whether the price contains tax. Text, so a new value is not an error.</summary>
    [JsonPropertyName("taxInclusion")]
    public string? TaxInclusion { get; init; }

    /// <summary>The selection was voided.</summary>
    [JsonPropertyName("voided")]
    public bool? Voided { get; init; }

    /// <summary>Discounts applied to this item.</summary>
    [JsonPropertyName("appliedDiscounts")]
    public IReadOnlyList<AppliedDiscount>? AppliedDiscounts { get; init; }

    /// <summary>Modifiers of this item.</summary>
    [JsonPropertyName("modifiers")]
    public IReadOnlyList<Selection>? Modifiers { get; init; }
}
