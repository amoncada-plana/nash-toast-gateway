using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// Data sent with LOYALTY_REVERSE (T-48).
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>TransactionInformationReverse</c>.
/// </summary>
public sealed record TransactionInformationReverse
{
    /// <summary>Identifier of the loyalty account. May be card swipe data (O-15): never log it.</summary>
    [JsonPropertyName("loyaltyIdentifier")]
    public string? LoyaltyIdentifier { get; init; }

    /// <summary>Id of the previous transaction to reverse.</summary>
    [JsonPropertyName("transactionId")]
    public string? TransactionId { get; init; }

    /// <summary>Redemptions to reverse; absent means all redemptions of the transaction.</summary>
    [JsonPropertyName("redemptions")]
    public IReadOnlyList<Redemption>? Redemptions { get; init; }

    /// <summary>Never reveals the identifier.</summary>
    public override string ToString() => $"{nameof(TransactionInformationReverse)}({TransactionId})";
}
