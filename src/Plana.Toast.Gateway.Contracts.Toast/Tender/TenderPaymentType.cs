using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Tender;

/// <summary>
/// Values of <c>TenderPayment.type</c>. Which one the gateway sends is open item O-25.
/// Source: Toast Tender Integration API 0.1.0. Wire names are exact; do not add values the spec does not list.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<TenderPaymentType>))]
public enum TenderPaymentType
{
    /// <summary><c>CREDIT</c>.</summary>
    [JsonStringEnumMemberName("CREDIT")]
    Credit,

    /// <summary><c>STORED_VALUE</c>.</summary>
    [JsonStringEnumMemberName("STORED_VALUE")]
    StoredValue,

    /// <summary><c>REWARD</c>.</summary>
    [JsonStringEnumMemberName("REWARD")]
    Reward,

    /// <summary><c>OTHER</c>.</summary>
    [JsonStringEnumMemberName("OTHER")]
    Other,

    /// <summary><c>UNDETERMINED</c>.</summary>
    [JsonStringEnumMemberName("UNDETERMINED")]
    Undetermined,
}
