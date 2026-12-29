using Microsoft.EntityFrameworkCore;

using Plana.Toast.Gateway.Application.Ports.Menus;

namespace Plana.Toast.Gateway.Infrastructure.Persistence;

/// <summary>The menu copy in PostgreSQL (ledger-schema-proposal.md Part 2).</summary>
internal sealed class EfMenuStore(GatewayDbContext db) : IMenuStore
{
    public async Task<MenuSyncState?> GetStateAsync(string restaurantExternalId, CancellationToken cancellationToken)
    {
        var row = await db.MenuSyncs.AsNoTracking()
            .SingleOrDefaultAsync(r => r.RestaurantExternalId == restaurantExternalId, cancellationToken).ConfigureAwait(false);
        return row is null ? null : new MenuSyncState(row.ToastLastUpdated, row.LastSuccessAt, row.LastAttemptAt, row.LastError);
    }

    public async Task<IReadOnlyList<MenuItemTags>?> GetItemsAsync(string restaurantExternalId, CancellationToken cancellationToken)
    {
        var synced = await db.MenuSyncs.AsNoTracking()
            .AnyAsync(r => r.RestaurantExternalId == restaurantExternalId && r.LastSuccessAt != null, cancellationToken).ConfigureAwait(false);
        if (!synced)
        {
            return null;
        }

        var rows = await db.MenuItems.AsNoTracking()
            .Where(r => r.RestaurantExternalId == restaurantExternalId)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        return [.. rows.Select(r => new MenuItemTags(new MenuItemKey(r.ItemGuid, r.GroupGuid), r.Name, r.Tags))];
    }

    public async Task ReplaceAsync(MenuReplacement replacement, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(replacement);
        var id = replacement.RestaurantExternalId;

        // One transaction: a failure leaves the last good copy (§3.2).
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        await db.MenuItems.Where(r => r.RestaurantExternalId == id).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);

        // Toast can list the same item twice in one group (e.g. in two menus); keep one row with every tag.
        db.MenuItems.AddRange(replacement.Items
            .GroupBy(i => i.Key)
            .Select(g => new MenuItemRow
            {
                RestaurantExternalId = id,
                ItemGuid = g.Key.ItemGuid,
                GroupGuid = g.Key.GroupGuid,
                Name = Cut(g.First().Name, MenuNames.NameLength),
                Tags = [.. g.SelectMany(i => i.Tags).Distinct(StringComparer.Ordinal)],
            }));

        var sync = await FindOrAddSyncAsync(id, replacement.PropertyId, cancellationToken).ConfigureAwait(false);
        sync.ToastLastUpdated = replacement.ToastLastUpdated is null ? null : Cut(replacement.ToastLastUpdated, MenuNames.LastUpdatedLength);
        sync.LastSuccessAt = replacement.SyncedAt;
        sync.LastAttemptAt = replacement.SyncedAt;
        sync.LastError = null;

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        db.ChangeTracker.Clear();
    }

    public async Task RecordFailureAsync(
        string restaurantExternalId, string propertyId, string errorCode, DateTimeOffset attemptedAt, CancellationToken cancellationToken)
    {
        var sync = await FindOrAddSyncAsync(restaurantExternalId, propertyId, cancellationToken).ConfigureAwait(false);
        sync.LastAttemptAt = attemptedAt;
        sync.LastError = Cut(errorCode, MenuNames.ErrorLength);
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        db.ChangeTracker.Clear();
    }

    private async Task<MenuSyncRow> FindOrAddSyncAsync(string restaurantExternalId, string propertyId, CancellationToken cancellationToken)
    {
        var row = await db.MenuSyncs.SingleOrDefaultAsync(r => r.RestaurantExternalId == restaurantExternalId, cancellationToken).ConfigureAwait(false);
        if (row is null)
        {
            row = new MenuSyncRow { RestaurantExternalId = restaurantExternalId, PropertyId = propertyId };
            db.MenuSyncs.Add(row);
        }

        row.PropertyId = propertyId;
        return row;
    }

    private static string Cut(string value, int length) => value.Length <= length ? value : value[..length];
}
