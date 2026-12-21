using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// Tells which loyalty offer an applied discount comes from (T-55).
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>LoyaltyDetails</c>.
/// </summary>
public sealed record LoyaltyDetails
{
    /// <summary>Loyalty provider; <c>INTEGRATION</c> for this API.</summary>
    [JsonPropertyName("vendor")]
    public string? Vendor { get; init; }

    /// <summary>Identifier of the discount that the loyalty provider recognizes.</summary>
    [JsonPropertyName("referenceId")]
    public string? ReferenceId { get; init; }
}
