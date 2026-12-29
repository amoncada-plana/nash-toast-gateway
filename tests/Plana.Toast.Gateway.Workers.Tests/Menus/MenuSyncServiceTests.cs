using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Menus;
using Plana.Toast.Gateway.Application.Ports.Menus;
using Plana.Toast.Gateway.Workers.Menus;

namespace Plana.Toast.Gateway.Workers.Tests.Menus;

public sealed class MenuSyncServiceTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ACrashingRestaurant_DoesNotStopTheOthers()
    {
        var store = new Store { CrashFor = "R1" };
        var toast = new Toast();

        await Service(store, toast, enabled: true).RunOnceAsync(Ct);

        Assert.Equal(["R1", "R2"], toast.Asked);
        Assert.Equal(["R2"], store.Replaced);
    }

    [Fact]
    public async Task Disabled_CallsToastNever()
    {
        var toast = new Toast();
        using var service = Service(new Store(), toast, enabled: false);

        await service.StartAsync(Ct);
        await service.ExecuteTask!;

        Assert.Empty(toast.Asked);
    }

    private static MenuSyncService Service(Store store, Toast toast, bool enabled)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IPropertySettingsProvider>(new TwoRestaurants());
        services.AddSingleton<IMenuStore>(store);
        services.AddSingleton<IToastMenuSource>(toast);
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<MenuSync>();
        var provider = services.BuildServiceProvider();
        return new MenuSyncService(
            provider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new MenuSyncOptions { Enabled = enabled }),
            TimeProvider.System,
            NullLogger<MenuSyncService>.Instance);
    }

    private static PropertySettings Property() => new()
    {
        Id = "nash",
        PlayerSystem = "FAKE",
        KeyedAccountNumberAllowed = false,
        PointsAccountType = "1",
        CompsAccountType = "2",
        DebitTransactionType = "5",
        PointsEligibleTag = "Points eligible",
        CompsEligibleTag = "Comp eligible",
        BalanceDisplayTemplate = "{Comp}",
    };

    private sealed class TwoRestaurants : IPropertySettingsProvider
    {
        public ValueTask<PropertySettings?> FindByRestaurantAsync(string restaurantExternalId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<PropertySettings?>(Property());

        public ValueTask<IReadOnlyList<RestaurantSettings>> ListRestaurantsAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<RestaurantSettings>>([new("R1", Property()), new("R2", Property())]);
    }

    private sealed class Toast : IToastMenuSource
    {
        public List<string> Asked { get; } = [];

        public Task<Result<string>> GetLastUpdatedAsync(string restaurantExternalId, CancellationToken cancellationToken)
        {
            Asked.Add(restaurantExternalId);
            return Task.FromResult(Result<string>.Success("v1"));
        }

        public Task<Result<ToastMenu>> GetMenuAsync(string restaurantExternalId, CancellationToken cancellationToken) =>
            Task.FromResult(Result<ToastMenu>.Success(new ToastMenu("v1", [])));
    }

    private sealed class Store : IMenuStore
    {
        public string? CrashFor { get; init; }

        public List<string> Replaced { get; } = [];

        public Task<MenuSyncState?> GetStateAsync(string restaurantExternalId, CancellationToken cancellationToken) =>
            Task.FromResult<MenuSyncState?>(null);

        public Task<IReadOnlyList<MenuItemTags>?> GetItemsAsync(string restaurantExternalId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<MenuItemTags>?>(null);

        public Task ReplaceAsync(MenuReplacement replacement, CancellationToken cancellationToken)
        {
            if (replacement.RestaurantExternalId == CrashFor)
            {
                throw new InvalidOperationException("database down");
            }

            Replaced.Add(replacement.RestaurantExternalId);
            return Task.CompletedTask;
        }

        public Task RecordFailureAsync(
            string restaurantExternalId, string propertyId, string errorCode, DateTimeOffset attemptedAt, CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }
}
