using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// LOYALTY_SEARCH criteria. Personal data: never log it.
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>AccountSearchCriteria</c>.
/// </summary>
public sealed record AccountSearchCriteria
{
    /// <summary>First or given name.</summary>
    [JsonPropertyName("firstName")]
    public string? FirstName { get; init; }

    /// <summary>Last or family name.</summary>
    [JsonPropertyName("lastName")]
    public string? LastName { get; init; }

    /// <summary>Email address.</summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }

    /// <summary>Telephone number: ten digits with no other characters.</summary>
    [JsonPropertyName("phone")]
    public string? Phone { get; init; }

    /// <summary>Never reveals the criteria.</summary>
    public override string ToString() => nameof(AccountSearchCriteria);
}
