namespace Plana.Toast.Gateway.Application.Ports.Menus;

/// <summary>The last good copy of each restaurant's menu tags (ledger-schema-proposal.md Part 2).</summary>
public interface IMenuStore
{
    /// <summary>The sync state of the restaurant; null when it was never attempted.</summary>
    Task<MenuSyncState?> GetStateAsync(string restaurantExternalId, CancellationToken cancellationToken);

    /// <summary>The restaurant's items; null when its menu was never read successfully.</summary>
    Task<IReadOnlyList<MenuItemTags>?> GetItemsAsync(string restaurantExternalId, CancellationToken cancellationToken);

    /// <summary>Replaces every item of the restaurant in one transaction, so a failed sync keeps the last good copy.</summary>
    Task ReplaceAsync(MenuReplacement replacement, CancellationToken cancellationToken);

    /// <summary>Records a failed attempt; the last good copy stays.</summary>
    Task RecordFailureAsync(
        string restaurantExternalId, string propertyId, string errorCode, DateTimeOffset attemptedAt, CancellationToken cancellationToken);
}
