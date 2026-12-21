using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// Data sent with LOYALTY_TRANSFER (not supported, D-22).
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>TransactionInformationTransfer</c>.
/// </summary>
public sealed record TransactionInformationTransfer
{
    /// <summary>Identifier of the current account. Never log it.</summary>
    [JsonPropertyName("fromLoyaltyIdentifier")]
    public string? FromLoyaltyIdentifier { get; init; }

    /// <summary>Identifier of the account to transfer to. Never log it.</summary>
    [JsonPropertyName("toLoyaltyIdentifier")]
    public string? ToLoyaltyIdentifier { get; init; }

    /// <summary>Never reveals the identifiers.</summary>
    public override string ToString() => nameof(TransactionInformationTransfer);
}
