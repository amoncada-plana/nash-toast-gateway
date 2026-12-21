using System.Text.Json.Serialization;

namespace Plana.Toast.Gateway.Contracts.Toast.Loyalty;

/// <summary>
/// Reference to a Toast configuration entity, such as a menu item or menu group (T-54).
/// Source: Toast Loyalty Integration API 1.1.0, schema <c>ConfigReference</c>.
/// </summary>
public sealed record ConfigReference
{
    /// <summary>GUID maintained by Toast.</summary>
    [JsonPropertyName("guid")]
    public string? Guid { get; init; }

    /// <summary>Identifier shared by all versions of the entity in a restaurant group.</summary>
    [JsonPropertyName("multiLocationId")]
    public string? MultiLocationId { get; init; }
}
