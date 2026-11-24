using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Tender;

/// <summary>
/// TENDER_SEARCH result (T-16).
/// Source: Toast Tender Integration API 0.1.0, schema <c>TransactionResponseSearch</c>.
/// </summary>
public sealed record TransactionResponseSearch
{
    /// <summary>Accounts matching the search terms.</summary>
    [JsonPropertyName("searchResults")]
    public IReadOnlyList<AccountInfo>? SearchResults { get; init; }
}
