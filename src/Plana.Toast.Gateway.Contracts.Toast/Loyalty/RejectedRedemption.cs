using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// A submitted redemption that is not valid (T-46).
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>RejectedRedemption</c>.
/// </summary>
public sealed record RejectedRedemption
{
    /// <summary>The redemption as Toast sent it, including its <c>appliedDiscountGuid</c>.</summary>
    [JsonPropertyName("redemption")]
    public required Redemption Redemption { get; init; }

    /// <summary>Why the discount was rejected.</summary>
    [JsonPropertyName("message")]
    public string? Message { get; init; }
}
