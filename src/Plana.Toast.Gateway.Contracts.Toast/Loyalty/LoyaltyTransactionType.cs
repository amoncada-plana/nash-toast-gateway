using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// Values of the Toast-Transaction-Type header for loyalty requests (T-06).
/// Source: Toast Loyalty Integration API 1.1.0. Wire names are exact; do not add values the spec does not list.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<LoyaltyTransactionType>))]
public enum LoyaltyTransactionType
{
    /// <summary><c>LOYALTY_INQUIRE</c>.</summary>
    [JsonStringEnumMemberName("LOYALTY_INQUIRE")]
    LoyaltyInquire,

    /// <summary><c>LOYALTY_SEARCH</c>.</summary>
    [JsonStringEnumMemberName("LOYALTY_SEARCH")]
    LoyaltySearch,

    /// <summary><c>LOYALTY_SIGNUP</c>.</summary>
    [JsonStringEnumMemberName("LOYALTY_SIGNUP")]
    LoyaltySignup,

    /// <summary><c>LOYALTY_REDEEM</c>.</summary>
    [JsonStringEnumMemberName("LOYALTY_REDEEM")]
    LoyaltyRedeem,

    /// <summary><c>LOYALTY_ACCRUE</c>.</summary>
    [JsonStringEnumMemberName("LOYALTY_ACCRUE")]
    LoyaltyAccrue,

    /// <summary><c>LOYALTY_REVERSE</c>.</summary>
    [JsonStringEnumMemberName("LOYALTY_REVERSE")]
    LoyaltyReverse,

    /// <summary><c>LOYALTY_TRANSFER</c>.</summary>
    [JsonStringEnumMemberName("LOYALTY_TRANSFER")]
    LoyaltyTransfer,
}
