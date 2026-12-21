using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// The subset of the Toast check model the gateway reads. Other members are ignored.
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>Check</c>.
/// </summary>
public sealed record Check
{
    /// <summary>GUID maintained by Toast.</summary>
    [JsonPropertyName("guid")]
    public string? Guid { get; init; }

    /// <summary>Type of the object.</summary>
    [JsonPropertyName("entityType")]
    public string? EntityType { get; init; }

    /// <summary>External identifier.</summary>
    [JsonPropertyName("externalId")]
    public string? ExternalId { get; init; }

    /// <summary>Display number; not guaranteed to be unique.</summary>
    [JsonPropertyName("displayNumber")]
    public string? DisplayNumber { get; init; }

    /// <summary>Amount due after discounts, before tax (USD).</summary>
    [JsonPropertyName("amount")]
    public decimal? Amount { get; init; }

    /// <summary>Computed tax amount (USD).</summary>
    [JsonPropertyName("taxAmount")]
    public decimal? TaxAmount { get; init; }

    /// <summary>Total amount due including discounts and taxes (USD).</summary>
    [JsonPropertyName("totalAmount")]
    public decimal? TotalAmount { get; init; }

    /// <summary>The check was voided.</summary>
    [JsonPropertyName("voided")]
    public bool? Voided { get; init; }

    /// <summary>Items on the check (T-54).</summary>
    [JsonPropertyName("selections")]
    public IReadOnlyList<Selection>? Selections { get; init; }

    /// <summary>Discounts applied to the check, including our own offers (T-55).</summary>
    [JsonPropertyName("appliedDiscounts")]
    public IReadOnlyList<AppliedDiscount>? AppliedDiscounts { get; init; }
}
