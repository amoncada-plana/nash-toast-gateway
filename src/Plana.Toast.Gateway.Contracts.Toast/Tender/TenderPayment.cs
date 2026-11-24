using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Tender;

/// <summary>
/// A tender payment (T-17).
/// Source: Toast Tender Integration API 0.1.0, schema <c>TenderPayment</c>.
/// </summary>
public sealed record TenderPayment
{
    /// <summary>Name displayed on the check. Required by Toast.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }

    /// <summary>Provider identifier for this payment.</summary>
    [JsonPropertyName("identifier")]
    public string? Identifier { get; init; }

    /// <summary>Payment method (value to use: open item O-25).</summary>
    [JsonPropertyName("type")]
    public TenderPaymentType? Type { get; init; }

    /// <summary>Amount of this payment, excluding tips. Required by Toast.</summary>
    [JsonPropertyName("amount")]
    public decimal? Amount { get; init; }

    /// <summary>Amount tipped on this payment.</summary>
    [JsonPropertyName("tipAmount")]
    public decimal? TipAmount { get; init; }

    /// <summary>GUID of the Toast payment object, when Toast applied the payment.</summary>
    [JsonPropertyName("paymentGuid")]
    public Guid? PaymentGuid { get; init; }
}
