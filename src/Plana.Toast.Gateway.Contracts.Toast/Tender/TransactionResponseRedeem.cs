using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Tender;

/// <summary>
/// TENDER_REDEEM result.
/// Source: Toast Tender Integration API 0.1.0, schema <c>TransactionResponseRedeem</c>.
/// </summary>
public sealed record TransactionResponseRedeem
{
    /// <summary>Account associated with the tender identifier.</summary>
    [JsonPropertyName("account")]
    public AccountInfo? Account { get; init; }
}
