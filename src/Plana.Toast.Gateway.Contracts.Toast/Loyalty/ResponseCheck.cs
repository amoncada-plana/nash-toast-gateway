using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// LOYALTY_INQUIRE, LOYALTY_REDEEM or LOYALTY_ACCRUE result (D-32).
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>ResponseCheck</c>.
/// </summary>
public sealed record ResponseCheck
{
    /// <summary>The account.</summary>
    [JsonPropertyName("accountInfo")]
    public AccountInfo? AccountInfo { get; init; }

    /// <summary>Offers available to the account holder.</summary>
    [JsonPropertyName("offers")]
    public IReadOnlyList<Offer>? Offers { get; init; }

    /// <summary>Submitted redemptions that are not valid (T-46).</summary>
    [JsonPropertyName("rejectedRedemptions")]
    public IReadOnlyList<RejectedRedemption>? RejectedRedemptions { get; init; }

    /// <summary>Submitted redemptions that are valid (T-45).</summary>
    [JsonPropertyName("appliedRedemptions")]
    public IReadOnlyList<Redemption>? AppliedRedemptions { get; init; }

    /// <summary>Optional message to relay to the guest.</summary>
    [JsonPropertyName("userMessage")]
    public string? UserMessage { get; init; }

    /// <summary>Redemption limit: maxRedemptions is 0 only when no offers are returned (D-32).</summary>
    [JsonPropertyName("redemptionLimit")]
    public RedemptionLimit? RedemptionLimit { get; init; }
}
