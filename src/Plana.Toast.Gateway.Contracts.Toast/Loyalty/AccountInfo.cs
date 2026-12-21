using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// A loyalty account (T-22).
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>AccountInfo</c>.
/// </summary>
public sealed record AccountInfo
{
    /// <summary>Unique identifier for this account.</summary>
    [JsonPropertyName("identifier")]
    public string? Identifier { get; init; }

    /// <summary>First or given name of the account holder.</summary>
    [JsonPropertyName("firstName")]
    public string? FirstName { get; init; }

    /// <summary>Last or family name of the account holder.</summary>
    [JsonPropertyName("lastName")]
    public string? LastName { get; init; }

    /// <summary>Phone number of the account holder.</summary>
    [JsonPropertyName("phone")]
    public string? Phone { get; init; }

    /// <summary>Email address of the account holder.</summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }

    /// <summary>Formatted points balance (string, INQUIRE only, D-32).</summary>
    [JsonPropertyName("pointsBalance")]
    public string? PointsBalance { get; init; }

    /// <summary>Never reveals personal data.</summary>
    public override string ToString() => nameof(AccountInfo);
}
