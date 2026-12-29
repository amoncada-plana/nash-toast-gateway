namespace Plana.Toast.Gateway.Application.Ports.Menus;

/// <summary>A new copy of a restaurant's menu tags.</summary>
public sealed record MenuReplacement
{
    /// <summary>Toast-Restaurant-External-ID.</summary>
    public required string RestaurantExternalId { get; init; }

    /// <summary>Property of the restaurant.</summary>
    public required string PropertyId { get; init; }

    /// <summary>Toast's <c>lastUpdated</c> of this copy.</summary>
    public required string? ToastLastUpdated { get; init; }

    /// <summary>Every item in every group.</summary>
    public required IReadOnlyList<MenuItemTags> Items { get; init; }

    /// <summary>When it was read.</summary>
    public required DateTimeOffset SyncedAt { get; init; }
}
