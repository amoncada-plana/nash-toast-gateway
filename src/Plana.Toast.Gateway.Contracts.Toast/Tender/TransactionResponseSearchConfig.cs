using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Tender;

/// <summary>
/// TENDER_SEARCH_CONFIG result (T-14).
/// Source: Toast Tender Integration API 0.1.0, schema <c>TransactionResponseSearchConfig</c>.
/// </summary>
public sealed record TransactionResponseSearchConfig
{
    /// <summary>Supported search terms; Toast displays the first four.</summary>
    [JsonPropertyName("searchTermNames")]
    public IReadOnlyList<KeyValue>? SearchTermNames { get; init; }
}
