using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Ports.Menus;

namespace Plana.Toast.Gateway.Application.Menus;

/// <summary>
/// Refreshes one restaurant's menu copy (P1.5.2): asks Toast when the menu last changed and reads the whole menu only when
/// it is newer than the stored copy, as Toast recommends (T-57). A failure keeps the last good copy.
/// </summary>
public sealed class MenuSync(IToastMenuSource toast, IMenuStore store, TimeProvider clock)
{
    /// <summary>Syncs one restaurant.</summary>
    public async Task<MenuSyncResult> SyncAsync(RestaurantSettings restaurant, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(restaurant);
        var id = restaurant.RestaurantExternalId;
        var state = await store.GetStateAsync(id, cancellationToken).ConfigureAwait(false);

        var lastUpdated = await toast.GetLastUpdatedAsync(id, cancellationToken).ConfigureAwait(false);
        if (lastUpdated.IsFailure)
        {
            return await FailAsync(restaurant, lastUpdated.Error, cancellationToken).ConfigureAwait(false);
        }

        if (state?.LastSuccessAt is not null && string.Equals(state.ToastLastUpdated, lastUpdated.Value, StringComparison.Ordinal))
        {
            return MenuSyncResult.Unchanged;
        }

        var menu = await toast.GetMenuAsync(id, cancellationToken).ConfigureAwait(false);
        if (menu.IsFailure)
        {
            return await FailAsync(restaurant, menu.Error, cancellationToken).ConfigureAwait(false);
        }

        await store.ReplaceAsync(
            new MenuReplacement
            {
                RestaurantExternalId = id,
                PropertyId = restaurant.Property.Id,
                ToastLastUpdated = menu.Value.LastUpdated ?? lastUpdated.Value,
                Items = menu.Value.Items,
                SyncedAt = clock.GetUtcNow(),
            },
            cancellationToken).ConfigureAwait(false);
        return MenuSyncResult.Updated(menu.Value.Items.Count);
    }

    private async Task<MenuSyncResult> FailAsync(RestaurantSettings restaurant, Error error, CancellationToken cancellationToken)
    {
        await store.RecordFailureAsync(
            restaurant.RestaurantExternalId, restaurant.Property.Id, error.Code, clock.GetUtcNow(), cancellationToken).ConfigureAwait(false);
        return MenuSyncResult.Failed(error);
    }
}
