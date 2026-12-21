using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// Check data sent with LOYALTY_INQUIRE, LOYALTY_REDEEM and LOYALTY_ACCRUE.
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>TransactionInformationCheck</c>.
/// </summary>
public sealed record TransactionInformationCheck
{
    /// <summary>Our token, or the value read from the card or typed by staff (T-41, O-15). Never log it.</summary>
    [JsonPropertyName("loyaltyIdentifier")]
    public string? LoyaltyIdentifier { get; init; }

    /// <summary>Toast identifier of the order that contains the check.</summary>
    [JsonPropertyName("orderGuid")]
    public string? OrderGuid { get; init; }

    /// <summary>The check.</summary>
    [JsonPropertyName("check")]
    public Check? Check { get; init; }

    /// <summary>Offers to redeem, or already redeemed, on the check (T-45).</summary>
    [JsonPropertyName("redemptions")]
    public IReadOnlyList<Redemption>? Redemptions { get; init; }

    /// <summary>Never reveals the identifier.</summary>
    public override string ToString() => $"{nameof(TransactionInformationCheck)}(order {OrderGuid})";
}
