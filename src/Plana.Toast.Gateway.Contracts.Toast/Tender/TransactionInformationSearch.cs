using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Tender;

/// <summary>
/// TENDER_SEARCH request data (T-15).
/// Source: Toast Tender Integration API 0.1.0, schema <c>TransactionInformationSearch</c>.
/// </summary>
public sealed record TransactionInformationSearch
{
    /// <summary>Decrypted data from card swipe. Sensitive: never log or store.</summary>
    [JsonPropertyName("swipeData")]
    public string? SwipeData { get; init; }

    /// <summary>Data from a barcode or QR code scan.</summary>
    [JsonPropertyName("scanData")]
    public string? ScanData { get; init; }

    /// <summary>Terms to search against (keys from TENDER_SEARCH_CONFIG).</summary>
    [JsonPropertyName("searchTerms")]
    public IReadOnlyList<KeyValue>? SearchTerms { get; init; }

    /// <summary>GUID of the order associated with the search request.</summary>
    [JsonPropertyName("orderGuid")]
    public Guid? OrderGuid { get; init; }

    /// <summary>GUID of the check associated with the search request.</summary>
    [JsonPropertyName("checkGuid")]
    public Guid? CheckGuid { get; init; }

    /// <summary>GUID of the revenue center associated with the search request.</summary>
    [JsonPropertyName("revenueCenterGuid")]
    public Guid? RevenueCenterGuid { get; init; }
}
