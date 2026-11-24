using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Tender;

/// <summary>
/// A key-value pair used for search terms and account properties (T-14).
/// Source: Toast Tender Integration API 0.1.0, schema <c>KeyValue</c>.
/// </summary>
public sealed record KeyValue
{
    /// <summary>The key.</summary>
    [JsonPropertyName("key")]
    public string? Key { get; init; }

    /// <summary>The value.</summary>
    [JsonPropertyName("value")]
    public string? Value { get; init; }

    /// <summary>Optional purpose of the pair.</summary>
    [JsonPropertyName("tenderPropertyType")]
    public TenderPropertyType? TenderPropertyType { get; init; }

    /// <summary>Optional maximum input length for a search term.</summary>
    [JsonPropertyName("maxLength")]
    public int? MaxLength { get; init; }
}
