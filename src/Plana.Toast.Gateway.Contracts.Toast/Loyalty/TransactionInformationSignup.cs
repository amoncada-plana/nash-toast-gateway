using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// Data sent with LOYALTY_SIGNUP (always declined, D-20). Personal data: never log it.
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>TransactionInformationSignup</c>.
/// </summary>
public sealed record TransactionInformationSignup
{
    /// <summary>Telephone number: ten digits with no other characters.</summary>
    [JsonPropertyName("phone")]
    public string? Phone { get; init; }

    /// <summary>Email address.</summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }

    /// <summary>Never reveals the contact data.</summary>
    public override string ToString() => nameof(TransactionInformationSignup);
}
