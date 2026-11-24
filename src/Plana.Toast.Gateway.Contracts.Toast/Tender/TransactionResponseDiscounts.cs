using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Tender;

/// <summary>
/// TENDER_RETRIEVE_DISCOUNTS result. The gateway always answers with an empty discount list (T-39).
/// Source: Toast Tender Integration API 0.1.0, schema <c>TransactionResponseDiscounts</c>.
/// </summary>
public sealed record TransactionResponseDiscounts
{
    /// <summary>Account associated with the tender identifier.</summary>
    [JsonPropertyName("account")]
    public AccountInfo? Account { get; init; }

    /// <summary>Discounts to apply to the check (always empty).</summary>
    [JsonPropertyName("tenderDiscounts")]
    public IReadOnlyList<TenderDiscount>? TenderDiscounts { get; init; }
}
