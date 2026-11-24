using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// Source-generated System.Text.Json metadata for the loyalty endpoint. Null members are not written, except
/// <see cref="RedemptionLimit.MaxRedemptions"/> (null has a meaning there); unknown members are ignored.
/// </summary>
[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(LoyaltyTransaction))]
[JsonSerializable(typeof(LoyaltyTransactionResponse))]
public sealed partial class LoyaltyJsonContext : JsonSerializerContext;
