using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// LOYALTY_INQUIRE result (D-32).
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>ResponseCheck</c>.
/// </summary>
public sealed record ResponseCheck
{
    /// <summary>The account.</summary>
    [JsonPropertyName("accountInfo")]
    public AccountInfo? AccountInfo { get; init; }

    /// <summary>Optional message to relay to the guest.</summary>
    [JsonPropertyName("userMessage")]
    public string? UserMessage { get; init; }

    /// <summary>Redemption limit; the gateway sends maxRedemptions = 0 (no offers, D-32).</summary>
    [JsonPropertyName("redemptionLimit")]
    public RedemptionLimit? RedemptionLimit { get; init; }
}
