using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// A discount available to the account holder (T-42). The gateway returns none until the D-38 offers are built (D-39).
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>Offer</c>. Only the members traced in T-42 are modelled.
/// </summary>
public sealed record Offer
{
    /// <summary>Unique per offer.</summary>
    [JsonPropertyName("identifier")]
    public string? Identifier { get; init; }

    /// <summary>Human-readable name.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>True when the offer can be applied to the submitted check.</summary>
    [JsonPropertyName("applicable")]
    public bool? Applicable { get; init; }

    /// <summary>What the offer covers.</summary>
    [JsonPropertyName("selectionType")]
    public OfferSelectionType? SelectionType { get; init; }

    /// <summary>Discount amount: optional on INQUIRE, required on REDEEM.</summary>
    [JsonPropertyName("amount")]
    public decimal? Amount { get; init; }
}
