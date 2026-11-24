using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// Maximum rewards the guest may redeem for this check (T-23): null = unlimited, 0 = none.
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>RedemptionLimit</c>.
/// </summary>
public sealed record RedemptionLimit
{
    /// <summary>Required member; always written, even when null (null means unlimited).</summary>
    [JsonPropertyName("maxRedemptions")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int? MaxRedemptions { get; init; }
}
