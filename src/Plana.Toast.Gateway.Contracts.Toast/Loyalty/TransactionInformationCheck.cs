using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// Check data sent with LOYALTY_INQUIRE.
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>TransactionInformationCheck</c>.
/// </summary>
public sealed record TransactionInformationCheck
{
    /// <summary>Identifier of the loyalty account (format defined by the provider).</summary>
    [JsonPropertyName("loyaltyIdentifier")]
    public string? LoyaltyIdentifier { get; init; }

    /// <summary>Toast identifier of the order that contains the check.</summary>
    [JsonPropertyName("orderGuid")]
    public string? OrderGuid { get; init; }

    /// <summary>The check.</summary>
    [JsonPropertyName("check")]
    public Check? Check { get; init; }
}
