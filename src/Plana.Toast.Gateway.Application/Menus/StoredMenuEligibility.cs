using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Ports.Menus;

namespace Plana.Toast.Gateway.Application.Menus;

/// <summary>
/// Reads the last good menu copy and applies the property's tag names (D-13), so a renamed tag needs only a settings change,
/// not a new sync. Tag names are compared without regard to case or surrounding spaces.
/// </summary>
public sealed class StoredMenuEligibility(IMenuStore store, IPropertySettingsProvider properties) : IMenuEligibilitySource
{
    /// <inheritdoc />
    public async Task<MenuEligibility?> FindAsync(string restaurantExternalId, CancellationToken cancellationToken)
    {
        var property = await properties.FindByRestaurantAsync(restaurantExternalId, cancellationToken).ConfigureAwait(false);
        if (property is null)
        {
            return null;
        }

        var items = await store.GetItemsAsync(restaurantExternalId, cancellationToken).ConfigureAwait(false);
        if (items is null)
        {
            return null;
        }

        var points = new HashSet<MenuItemKey>();
        var comps = new HashSet<MenuItemKey>();
        foreach (var item in items)
        {
            if (HasTag(item, property.PointsEligibleTag))
            {
                points.Add(item.Key);
            }

            if (HasTag(item, property.CompsEligibleTag))
            {
                comps.Add(item.Key);
            }
        }

        return new MenuEligibility(points, comps);
    }

    private static bool HasTag(MenuItemTags item, string tag) =>
        item.Tags.Any(t => string.Equals(t.Trim(), tag.Trim(), StringComparison.OrdinalIgnoreCase));
}
