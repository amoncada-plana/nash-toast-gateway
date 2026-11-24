using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Tender;

/// <summary>
/// Values of <c>KeyValue.tenderPropertyType</c>.
/// Source: Toast Tender Integration API 0.1.0. Wire names are exact; do not add values the spec does not list.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<TenderPropertyType>))]
public enum TenderPropertyType
{
    /// <summary><c>FOLIO</c>.</summary>
    [JsonStringEnumMemberName("FOLIO")]
    Folio,

    /// <summary><c>GUEST_NAME</c>.</summary>
    [JsonStringEnumMemberName("GUEST_NAME")]
    GuestName,

    /// <summary><c>GUEST_SURNAME</c>.</summary>
    [JsonStringEnumMemberName("GUEST_SURNAME")]
    GuestSurname,

    /// <summary><c>RESULT_NUMBER</c>.</summary>
    [JsonStringEnumMemberName("RESULT_NUMBER")]
    ResultNumber,

    /// <summary><c>REWARDS_LEVEL</c>.</summary>
    [JsonStringEnumMemberName("REWARDS_LEVEL")]
    RewardsLevel,

    /// <summary><c>ROOM_ID</c>.</summary>
    [JsonStringEnumMemberName("ROOM_ID")]
    RoomId,

    /// <summary><c>OTHER</c>.</summary>
    [JsonStringEnumMemberName("OTHER")]
    Other,
}
