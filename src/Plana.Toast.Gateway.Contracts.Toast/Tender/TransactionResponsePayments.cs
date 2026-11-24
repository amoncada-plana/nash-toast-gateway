using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Tender;

/// <summary>
/// TENDER_RETRIEVE_PAYMENTS result (T-17).
/// Source: Toast Tender Integration API 0.1.0, schema <c>TransactionResponsePayments</c>.
/// </summary>
public sealed record TransactionResponsePayments
{
    /// <summary>Account associated with the tender identifier.</summary>
    [JsonPropertyName("account")]
    public AccountInfo? Account { get; init; }

    /// <summary>Tender payments to apply to the check.</summary>
    [JsonPropertyName("tenderPayments")]
    public IReadOnlyList<TenderPayment>? TenderPayments { get; init; }
}
