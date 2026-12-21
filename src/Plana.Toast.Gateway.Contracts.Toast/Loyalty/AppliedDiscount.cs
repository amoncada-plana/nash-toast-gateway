using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// A discount applied to a check or selection (T-55). Only the members the gateway needs are modelled.
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>AppliedDiscount</c>.
/// </summary>
public sealed record AppliedDiscount
{
    /// <summary>GUID maintained by Toast; a redemption refers to it as <c>appliedDiscountGuid</c>.</summary>
    [JsonPropertyName("guid")]
    public string? Guid { get; init; }

    /// <summary>Name of the discount.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>Amount subtracted from the check or item (USD).</summary>
    [JsonPropertyName("discountAmount")]
    public decimal? DiscountAmount { get; init; }

    /// <summary>Loyalty discounts only: PENDING_APPLIED, APPLIED, PENDING_VOID or VOID. Text, so a new value is not an error.</summary>
    [JsonPropertyName("processingState")]
    public string? ProcessingState { get; init; }

    /// <summary>Set when the discount comes from a loyalty program.</summary>
    [JsonPropertyName("loyaltyDetails")]
    public LoyaltyDetails? LoyaltyDetails { get; init; }
}
