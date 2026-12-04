using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Tender;

/// <summary>
/// A tender account (T-16). <see cref="TenderIdentifier"/> is an opaque token, never a player ID or card number (D-30).
/// Source: Toast Tender Integration API 0.1.0, schema <c>AccountInfo</c>.
/// </summary>
public sealed record AccountInfo
{
    /// <summary>Unique, opaque identifier for this account.</summary>
    [JsonPropertyName("tenderIdentifier")]
    public string? TenderIdentifier { get; init; }

    /// <summary>Properties that identify the account (shown in search results).</summary>
    [JsonPropertyName("properties")]
    public IReadOnlyList<KeyValue>? Properties { get; init; }

    /// <summary>Supplemental properties, not shown in the search result list.</summary>
    [JsonPropertyName("additionalProperties")]
    public IReadOnlyList<KeyValue>? AdditionalProperties { get; init; }

    /// <summary>Terms Toast submits in a follow-up TENDER_SEARCH to expand this result.</summary>
    [JsonPropertyName("expansionSearchCriteria")]
    public IReadOnlyList<KeyValue>? ExpansionSearchCriteria { get; init; }
}
