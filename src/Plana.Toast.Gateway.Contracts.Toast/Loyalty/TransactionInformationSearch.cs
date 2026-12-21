using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// Data sent with LOYALTY_SEARCH.
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>TransactionInformationSearch</c>.
/// </summary>
public sealed record TransactionInformationSearch
{
    /// <summary>Criteria to match; at least one member is populated.</summary>
    [JsonPropertyName("searchCriteria")]
    public AccountSearchCriteria? SearchCriteria { get; init; }
}
