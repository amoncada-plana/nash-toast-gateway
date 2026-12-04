using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// Loyalty result codes, <c>LoyaltyTransactionResponse.transactionStatus</c> (T-10, D-22).
/// Source: Toast Loyalty Integration API 1.1.0. Wire names are exact; do not add values the spec does not list.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<LoyaltyTransactionStatus>))]
public enum LoyaltyTransactionStatus
{
    /// <summary><c>ACCEPT</c>.</summary>
    [JsonStringEnumMemberName("ACCEPT")]
    Accept,

    /// <summary><c>ERROR_INVALID_TOAST_TRANSACTION_TYPE</c>.</summary>
    [JsonStringEnumMemberName("ERROR_INVALID_TOAST_TRANSACTION_TYPE")]
    ErrorInvalidToastTransactionType,

    /// <summary><c>ERROR_ACCOUNT_INVALID</c>.</summary>
    [JsonStringEnumMemberName("ERROR_ACCOUNT_INVALID")]
    ErrorAccountInvalid,

    /// <summary><c>ERROR_INVALID_INPUT_PROPERTIES</c>.</summary>
    [JsonStringEnumMemberName("ERROR_INVALID_INPUT_PROPERTIES")]
    ErrorInvalidInputProperties,

    /// <summary><c>ERROR_TRANSACTION_DOES_NOT_EXIST</c>.</summary>
    [JsonStringEnumMemberName("ERROR_TRANSACTION_DOES_NOT_EXIST")]
    ErrorTransactionDoesNotExist,

    /// <summary><c>ERROR_INVALID_TOKEN</c>.</summary>
    [JsonStringEnumMemberName("ERROR_INVALID_TOKEN")]
    ErrorInvalidToken,

    /// <summary><c>ERROR_TRANSACTION_CANNOT_BE_REVERSED</c>.</summary>
    [JsonStringEnumMemberName("ERROR_TRANSACTION_CANNOT_BE_REVERSED")]
    ErrorTransactionCannotBeReversed,

    /// <summary><c>ERROR_INVALID_RESTAURANT</c>.</summary>
    [JsonStringEnumMemberName("ERROR_INVALID_RESTAURANT")]
    ErrorInvalidRestaurant,

    /// <summary><c>ERROR_INVALID_TRANSFER</c>.</summary>
    [JsonStringEnumMemberName("ERROR_INVALID_TRANSFER")]
    ErrorInvalidTransfer,

    /// <summary><c>ERROR_ALREADY_REGISTERED</c>.</summary>
    [JsonStringEnumMemberName("ERROR_ALREADY_REGISTERED")]
    ErrorAlreadyRegistered,
}
