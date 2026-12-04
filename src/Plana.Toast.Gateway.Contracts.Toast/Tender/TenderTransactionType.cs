using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Tender;

/// <summary>
/// Values of the Toast-Transaction-Type header for tender requests (T-07).
/// Source: Toast Tender Integration API 0.1.0. Wire names are exact; do not add values the spec does not list.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<TenderTransactionType>))]
public enum TenderTransactionType
{
    /// <summary><c>TENDER_SEARCH</c>.</summary>
    [JsonStringEnumMemberName("TENDER_SEARCH")]
    TenderSearch,

    /// <summary><c>TENDER_SEARCH_CONFIG</c>.</summary>
    [JsonStringEnumMemberName("TENDER_SEARCH_CONFIG")]
    TenderSearchConfig,

    /// <summary><c>TENDER_RETRIEVE_DISCOUNTS</c>.</summary>
    [JsonStringEnumMemberName("TENDER_RETRIEVE_DISCOUNTS")]
    TenderRetrieveDiscounts,

    /// <summary><c>TENDER_RETRIEVE_PAYMENTS</c>.</summary>
    [JsonStringEnumMemberName("TENDER_RETRIEVE_PAYMENTS")]
    TenderRetrievePayments,

    /// <summary><c>TENDER_REDEEM</c>.</summary>
    [JsonStringEnumMemberName("TENDER_REDEEM")]
    TenderRedeem,

    /// <summary><c>TENDER_GRATUITY</c>.</summary>
    [JsonStringEnumMemberName("TENDER_GRATUITY")]
    TenderGratuity,

    /// <summary><c>TENDER_REVERSE</c>.</summary>
    [JsonStringEnumMemberName("TENDER_REVERSE")]
    TenderReverse,
}
