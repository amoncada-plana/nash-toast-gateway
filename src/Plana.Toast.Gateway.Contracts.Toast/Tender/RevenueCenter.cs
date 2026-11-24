using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Tender;

/// <summary>
/// A Toast revenue center.
/// Source: Toast Tender Integration API 0.1.0, schema <c>RevenueCenter</c>.
/// </summary>
public sealed record RevenueCenter
{
    /// <summary>GUID maintained by Toast.</summary>
    [JsonPropertyName("guid")]
    public Guid? Guid { get; init; }

    /// <summary>Name of the revenue center.</summary>
    [JsonPropertyName("name")]
    public string? Name { get; init; }
}
