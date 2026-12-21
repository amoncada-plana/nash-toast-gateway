using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// Application of a redemption to one item.
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>ItemRedemptionInfo</c>.
/// </summary>
public sealed record ItemRedemptionInfo
{
    /// <summary>The <c>guid</c> of the selection on the check.</summary>
    [JsonPropertyName("selectionIdentifier")]
    public string? SelectionIdentifier { get; init; }

    /// <summary>Amount of the discount applied to this item.</summary>
    [JsonPropertyName("amount")]
    public decimal? Amount { get; init; }

    /// <summary>The <c>guid</c> of the applied discount on the selection.</summary>
    [JsonPropertyName("appliedDiscountIdentifier")]
    public string? AppliedDiscountIdentifier { get; init; }
}
