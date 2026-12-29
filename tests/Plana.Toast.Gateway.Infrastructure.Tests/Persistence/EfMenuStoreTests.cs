using Plana.Toast.Gateway.Application.Ports.Menus;
using Plana.Toast.Gateway.Infrastructure.Persistence;

namespace Plana.Toast.Gateway.Infrastructure.Tests.Persistence;

/// <summary>The menu copy against a real PostgreSQL database. Skipped without one (see <see cref="LedgerDatabase"/>).</summary>
public sealed class EfMenuStoreTests(LedgerDatabase database) : IClassFixture<LedgerDatabase>
{
    private static readonly DateTimeOffset Now = new(2026, 12, 29, 15, 0, 0, TimeSpan.Zero);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task NeverRead_HasNoItems_EvenAfterAFailure()
    {
        var restaurant = Guid.NewGuid().ToString();
        Assert.Null(await NewStore().GetStateAsync(restaurant, Ct));

        await NewStore().RecordFailureAsync(restaurant, "nash", MenuErrors.Unavailable.Code, Now, Ct);

        Assert.Null(await NewStore().GetItemsAsync(restaurant, Ct));
        var state = await NewStore().GetStateAsync(restaurant, Ct);
        Assert.Equal(new MenuSyncState(null, null, Now, MenuErrors.Unavailable.Code), state);
    }

    [Fact]
    public async Task Replace_SwapsTheWholeCopy_AndAFailureKeepsIt()
    {
        var restaurant = Guid.NewGuid().ToString();
        await NewStore().ReplaceAsync(Copy(restaurant, "v1", Item("a", "g", "Points eligible"), Item("b", "g")), Ct);
        await NewStore().ReplaceAsync(Copy(restaurant, "v2", Item("c", "g", "Comp eligible"), Item("c", "g", "Points eligible")), Ct);
        await NewStore().RecordFailureAsync(restaurant, "nash", MenuErrors.NotPublished.Code, Now.AddHours(1), Ct);

        var items = await NewStore().GetItemsAsync(restaurant, Ct);
        var state = await NewStore().GetStateAsync(restaurant, Ct);

        var only = Assert.Single(items!); // v1 rows are gone; the repeated item is one row with both tags
        Assert.Equal(new MenuItemKey("c", "g"), only.Key);
        Assert.Equal(["Comp eligible", "Points eligible"], only.Tags);
        Assert.Equal("v2", state!.ToastLastUpdated);
        Assert.Equal(Now, state.LastSuccessAt);
        Assert.Equal(Now.AddHours(1), state.LastAttemptAt);
        Assert.Equal(MenuErrors.NotPublished.Code, state.LastError);
    }

    [Fact]
    public async Task EmptyMenu_IsARead_WithNoItems()
    {
        var restaurant = Guid.NewGuid().ToString();
        await NewStore().ReplaceAsync(Copy(restaurant, "v1"), Ct);

        Assert.Empty((await NewStore().GetItemsAsync(restaurant, Ct))!);
    }

    private static MenuItemTags Item(string item, string group, params string[] tags) => new(new MenuItemKey(item, group), item, tags);

    private static MenuReplacement Copy(string restaurant, string lastUpdated, params MenuItemTags[] items) => new()
    {
        RestaurantExternalId = restaurant,
        PropertyId = "nash",
        ToastLastUpdated = lastUpdated,
        Items = items,
        SyncedAt = Now,
    };

    private EfMenuStore NewStore() => new(database.CreateContext());
}
