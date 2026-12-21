using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// An offer to be redeemed, or already redeemed, on a check.
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>Redemption</c>.
/// </summary>
public sealed record Redemption
{
    /// <summary>Identifier of the offer, as returned by the gateway.</summary>
    [JsonPropertyName("identifier")]
    public string? Identifier { get; init; }

    /// <summary>Item-level discount only: the selection it is attached to.</summary>
    [JsonPropertyName("selectionGuid")]
    public string? SelectionGuid { get; init; }

    /// <summary>GUID of the applied discount. Required inside a <see cref="RejectedRedemption"/>.</summary>
    [JsonPropertyName("appliedDiscountGuid")]
    public string? AppliedDiscountGuid { get; init; }

    /// <summary>GUID of a multi-item redemption.</summary>
    [JsonPropertyName("multiItemDiscountGuid")]
    public string? MultiItemDiscountGuid { get; init; }

    /// <summary>Amount the offer discounts.</summary>
    [JsonPropertyName("amount")]
    public decimal? Amount { get; init; }

    /// <summary>MULTI_ITEM offers only: the selections the offer was applied to.</summary>
    [JsonPropertyName("itemApplication")]
    public IReadOnlyList<ItemRedemptionInfo>? ItemApplication { get; init; }

    /// <summary>Number of times the offer was applied.</summary>
    [JsonPropertyName("quantity")]
    public decimal? Quantity { get; init; }

    /// <summary>Display name of the offer, at most 200 characters.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }
}
