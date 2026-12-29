using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Application.Ports.Menus;

/// <summary>
/// Which menu items carry the "Points eligible" / "Comp eligible" tags (D-13), directly or through their menu group. The tag
/// names are property settings, resolved when the menu is synced.
/// </summary>
public sealed class MenuEligibility
{
    private readonly IReadOnlySet<MenuItemKey> _points;
    private readonly IReadOnlySet<MenuItemKey> _comps;

    /// <summary>Creates the copy from the tagged items of each kind.</summary>
    public MenuEligibility(IReadOnlySet<MenuItemKey> pointsTagged, IReadOnlySet<MenuItemKey> compsTagged)
    {
        ArgumentNullException.ThrowIfNull(pointsTagged);
        ArgumentNullException.ThrowIfNull(compsTagged);
        _points = pointsTagged;
        _comps = compsTagged;
    }

    /// <summary>A menu that was read and has no tags: the whole check counts for both kinds.</summary>
    public static MenuEligibility Untagged { get; } = new(new HashSet<MenuItemKey>(), new HashSet<MenuItemKey>());

    /// <summary>True when at least one item has the tag of this kind, so only tagged items count.</summary>
    public bool HasTags(PlayerAccountKind kind) => Tagged(kind).Count > 0;

    /// <summary>
    /// True when a selection of this item, ordered from this group, counts for the kind: always when the kind has no tags;
    /// otherwise only when the item is tagged in that group. An item missing from the copy does not count (D-13).
    /// </summary>
    public bool Counts(PlayerAccountKind kind, string? itemGuid, string? groupGuid)
    {
        var tagged = Tagged(kind);
        return tagged.Count == 0
            || (itemGuid is not null && groupGuid is not null && tagged.Contains(new MenuItemKey(itemGuid, groupGuid)));
    }

    private IReadOnlySet<MenuItemKey> Tagged(PlayerAccountKind kind) => kind == PlayerAccountKind.Points ? _points : _comps;
}
