using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// LOYALTY_SEARCH result.
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>ResponseSearch</c>.
/// </summary>
public sealed record ResponseSearch
{
    /// <summary>Accounts that match the criteria.</summary>
    [JsonPropertyName("accounts")]
    public IReadOnlyList<AccountInfo>? Accounts { get; init; }
}
