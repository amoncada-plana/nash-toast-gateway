using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Tender;

/// <summary>
/// Tender result codes, schema <c>TenderTransactionStatus</c> (T-09, D-22).
/// Source: Toast Tender Integration API 0.1.0. Wire names are exact; do not add values the spec does not list.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<TenderTransactionStatus>))]
public enum TenderTransactionStatus
{
    /// <summary><c>ACCEPT</c>.</summary>
    [JsonStringEnumMemberName("ACCEPT")]
    Accept,

    /// <summary><c>ERROR</c>.</summary>
    [JsonStringEnumMemberName("ERROR")]
    Error,

    /// <summary><c>ERROR_INVALID_TOAST_TRANSACTION_TYPE</c>.</summary>
    [JsonStringEnumMemberName("ERROR_INVALID_TOAST_TRANSACTION_TYPE")]
    ErrorInvalidToastTransactionType,

    /// <summary><c>ERROR_INVALID_INPUT_PROPERTIES</c>.</summary>
    [JsonStringEnumMemberName("ERROR_INVALID_INPUT_PROPERTIES")]
    ErrorInvalidInputProperties,

    /// <summary><c>ERROR_INVALID_TOKEN</c>.</summary>
    [JsonStringEnumMemberName("ERROR_INVALID_TOKEN")]
    ErrorInvalidToken,

    /// <summary><c>ERROR_INVALID_RESTAURANT</c>.</summary>
    [JsonStringEnumMemberName("ERROR_INVALID_RESTAURANT")]
    ErrorInvalidRestaurant,

    /// <summary><c>ERROR_TRANSACTION_DOES_NOT_EXIST</c>.</summary>
    [JsonStringEnumMemberName("ERROR_TRANSACTION_DOES_NOT_EXIST")]
    ErrorTransactionDoesNotExist,

    /// <summary><c>ERROR_TRANSACTION_CANNOT_BE_REVERSED</c>.</summary>
    [JsonStringEnumMemberName("ERROR_TRANSACTION_CANNOT_BE_REVERSED")]
    ErrorTransactionCannotBeReversed,

    /// <summary><c>ERROR_ACCOUNT_INVALID</c>.</summary>
    [JsonStringEnumMemberName("ERROR_ACCOUNT_INVALID")]
    ErrorAccountInvalid,

    /// <summary><c>ERROR_ACCOUNT_NO_POST</c>.</summary>
    [JsonStringEnumMemberName("ERROR_ACCOUNT_NO_POST")]
    ErrorAccountNoPost,

    /// <summary><c>ERROR_CHECKED_OUT</c>.</summary>
    [JsonStringEnumMemberName("ERROR_CHECKED_OUT")]
    ErrorCheckedOut,

    /// <summary><c>ERROR_FOLIO_IN_USE</c>.</summary>
    [JsonStringEnumMemberName("ERROR_FOLIO_IN_USE")]
    ErrorFolioInUse,

    /// <summary><c>ERROR_INSUFFICIENT_FUNDS</c>.</summary>
    [JsonStringEnumMemberName("ERROR_INSUFFICIENT_FUNDS")]
    ErrorInsufficientFunds,

    /// <summary><c>ERROR_NETWORK</c>.</summary>
    [JsonStringEnumMemberName("ERROR_NETWORK")]
    ErrorNetwork,

    /// <summary><c>ERROR_UNABLE_TO_PROCESS</c>.</summary>
    [JsonStringEnumMemberName("ERROR_UNABLE_TO_PROCESS")]
    ErrorUnableToProcess,

    /// <summary><c>ERROR_UNABLE_TO_PROCESS_REASON</c>.</summary>
    [JsonStringEnumMemberName("ERROR_UNABLE_TO_PROCESS_REASON")]
    ErrorUnableToProcessReason,

    /// <summary><c>ERROR_UNMAPPED_SPECIFIC_ITEMIZER</c>.</summary>
    [JsonStringEnumMemberName("ERROR_UNMAPPED_SPECIFIC_ITEMIZER")]
    ErrorUnmappedSpecificItemizer,
}
