using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Adapters.NConnect.Players;

/// <summary>Business error body (O-04, samples/errors.sandbox.json). The description is never logged.</summary>
internal sealed class NConnectErrorBody
{
    [JsonPropertyName("ErrorCode")]
    public string? ErrorCode { get; init; }
}
