using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// What an offer covers (T-42).
/// Source: Toast Loyalty Integration API 1.1.0, <c>Offer.selectionType</c>. Wire names are exact.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<OfferSelectionType>))]
public enum OfferSelectionType
{
    /// <summary><c>CHECK</c>: the entire check.</summary>
    [JsonStringEnumMemberName("CHECK")]
    Check,

    /// <summary><c>ITEM</c>: one item.</summary>
    [JsonStringEnumMemberName("ITEM")]
    Item,

    /// <summary><c>MULTI_ITEM</c>: several items.</summary>
    [JsonStringEnumMemberName("MULTI_ITEM")]
    MultiItem,
}
