using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Menus;
using Plana.Toast.Gateway.Application.Ports.Menus;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Application.Tests.Loyalty;

namespace Plana.Toast.Gateway.Application.Tests.Menus;

/// <summary>The property's tag names applied to the stored copy (D-13).</summary>
public sealed class StoredMenuEligibilityTests
{
    private const string Restaurant = "R1";
    private static readonly DateTimeOffset Now = new(2026, 12, 29, 15, 0, 0, TimeSpan.Zero);

    private readonly InMemoryMenuStore _store = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task MenuNeverRead_IsNull_SoNoOffers()
    {
        Assert.Null(await Eligibility().FindAsync(Restaurant, Ct));
    }

    [Fact]
    public async Task RestaurantNotAllowed_IsNull()
    {
        await StoreAsync(Item("steak", "g", "Points eligible"));

        Assert.Null(await Eligibility().FindAsync("other", Ct));
    }

    [Fact]
    public async Task TagNames_MatchWithoutCaseOrSpaces_PerKindAndGroup()
    {
        await StoreAsync(Item("steak", "mains", " points ELIGIBLE "), Item("steak", "bar"), Item("wine", "bar", "comp eligible"));

        var menu = (await Eligibility().FindAsync(Restaurant, Ct))!;

        Assert.True(menu.Counts(PlayerAccountKind.Points, "steak", "mains"));
        Assert.False(menu.Counts(PlayerAccountKind.Points, "steak", "bar"));
        Assert.False(menu.Counts(PlayerAccountKind.Points, "wine", "bar"));
        Assert.True(menu.Counts(PlayerAccountKind.Comps, "wine", "bar"));
        Assert.False(menu.Counts(PlayerAccountKind.Comps, "steak", "mains"));
    }

    [Fact]
    public async Task OtherTagNames_AreIgnored_SoTheWholeCheckCounts()
    {
        await StoreAsync(Item("steak", "mains", "Spicy"));

        var menu = (await Eligibility().FindAsync(Restaurant, Ct))!;

        Assert.False(menu.HasTags(PlayerAccountKind.Points));
        Assert.False(menu.HasTags(PlayerAccountKind.Comps));
        Assert.True(menu.Counts(PlayerAccountKind.Points, "anything", "anywhere"));
    }

    [Fact]
    public async Task RenamedTagSetting_AppliesWithoutANewSync()
    {
        await StoreAsync(Item("steak", "mains", "Loyalty OK"));

        var menu = (await Eligibility(new LoyaltyTestKit().Property with { PointsEligibleTag = "Loyalty OK" }).FindAsync(Restaurant, Ct))!;

        Assert.True(menu.HasTags(PlayerAccountKind.Points));
        Assert.True(menu.Counts(PlayerAccountKind.Points, "steak", "mains"));
    }

    private static MenuItemTags Item(string item, string group, params string[] tags) => new(new MenuItemKey(item, group), item, tags);

    private Task StoreAsync(params MenuItemTags[] items) => _store.ReplaceAsync(
        new MenuReplacement { RestaurantExternalId = Restaurant, PropertyId = "nash", ToastLastUpdated = "v1", Items = items, SyncedAt = Now }, Ct);

    private StoredMenuEligibility Eligibility(PropertySettings? property = null) =>
        new(_store, new OneRestaurant(property ?? new LoyaltyTestKit().Property));

    private sealed class OneRestaurant(PropertySettings property) : IPropertySettingsProvider
    {
        public ValueTask<PropertySettings?> FindByRestaurantAsync(string restaurantExternalId, CancellationToken cancellationToken) =>
            ValueTask.FromResult(restaurantExternalId == Restaurant ? property : null);

        public ValueTask<IReadOnlyList<RestaurantSettings>> ListRestaurantsAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<RestaurantSettings>>([new RestaurantSettings(Restaurant, property)]);
    }
}
