using Plana.Toast.Gateway.Application.Ports.Menus;

namespace Plana.Toast.Gateway.Application.Tests.Menus;

/// <summary>In-memory <see cref="IMenuStore"/> with the same rules as the database one.</summary>
internal sealed class InMemoryMenuStore : IMenuStore
{
    private readonly Dictionary<string, MenuSyncState> _states = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IReadOnlyList<MenuItemTags>> _items = new(StringComparer.Ordinal);

    public int Replacements { get; private set; }

    public Task<MenuSyncState?> GetStateAsync(string restaurantExternalId, CancellationToken cancellationToken) =>
        Task.FromResult(_states.GetValueOrDefault(restaurantExternalId));

    public Task<IReadOnlyList<MenuItemTags>?> GetItemsAsync(string restaurantExternalId, CancellationToken cancellationToken) =>
        Task.FromResult(_states.GetValueOrDefault(restaurantExternalId)?.LastSuccessAt is null ? null : _items.GetValueOrDefault(restaurantExternalId));

    public Task ReplaceAsync(MenuReplacement replacement, CancellationToken cancellationToken)
    {
        Replacements++;
        _items[replacement.RestaurantExternalId] = replacement.Items;
        _states[replacement.RestaurantExternalId] = new MenuSyncState(replacement.ToastLastUpdated, replacement.SyncedAt, replacement.SyncedAt, null);
        return Task.CompletedTask;
    }

    public Task RecordFailureAsync(
        string restaurantExternalId, string propertyId, string errorCode, DateTimeOffset attemptedAt, CancellationToken cancellationToken)
    {
        var state = _states.GetValueOrDefault(restaurantExternalId) ?? new MenuSyncState(null, null, null, null);
        _states[restaurantExternalId] = state with { LastAttemptAt = attemptedAt, LastError = errorCode };
        return Task.CompletedTask;
    }
}
