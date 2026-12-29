using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Menus;
using Plana.Toast.Gateway.Application.Ports.Menus;
using Plana.Toast.Gateway.Application.Tests.Loyalty;

namespace Plana.Toast.Gateway.Application.Tests.Menus;

public sealed class MenuSyncTests
{
    private const string Restaurant = "R1";
    private static readonly RestaurantSettings Settings = new(Restaurant, new LoyaltyTestKit().Property);

    private readonly FakeToastMenuSource _toast = new();
    private readonly InMemoryMenuStore _store = new();
    private readonly FixedClock _clock = new(new DateTimeOffset(2026, 12, 29, 15, 0, 0, TimeSpan.Zero));

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FirstRun_ReadsTheMenu_AndStoresIt()
    {
        _toast.Menu = Result<ToastMenu>.Success(new ToastMenu("v1", [Item("steak", "Points eligible")]));

        var result = await Sync().SyncAsync(Settings, Ct);

        Assert.True(result.IsUpdated);
        Assert.Equal(1, result.ItemCount);
        Assert.Single((await _store.GetItemsAsync(Restaurant, Ct))!);
        Assert.Equal(new MenuSyncState("v1", _clock.GetUtcNow(), _clock.GetUtcNow(), null), await _store.GetStateAsync(Restaurant, Ct));
    }

    [Fact]
    public async Task UnchangedMenu_IsNotReadAgain()
    {
        await Sync().SyncAsync(Settings, Ct);

        var result = await Sync().SyncAsync(Settings, Ct);

        Assert.Same(MenuSyncResult.Unchanged, result);
        Assert.Equal(1, _toast.MenuCalls);
    }

    [Fact]
    public async Task ChangedMenu_IsReadAgain()
    {
        await Sync().SyncAsync(Settings, Ct);
        _toast.LastUpdated = Result<string>.Success("v2");
        _toast.Menu = Result<ToastMenu>.Success(new ToastMenu("v2", [Item("wine")]));

        var result = await Sync().SyncAsync(Settings, Ct);

        Assert.True(result.IsUpdated);
        Assert.Equal("wine", Assert.Single((await _store.GetItemsAsync(Restaurant, Ct))!).Name);
    }

    [Fact]
    public async Task FailedMetadata_IsRecorded_AndKeepsTheLastGoodCopy()
    {
        _toast.Menu = Result<ToastMenu>.Success(new ToastMenu("v1", [Item("steak")]));
        await Sync().SyncAsync(Settings, Ct);
        _toast.LastUpdated = Result<string>.Failure(MenuErrors.Unavailable);

        var result = await Sync().SyncAsync(Settings, Ct);

        Assert.Equal(MenuErrors.Unavailable, result.Error);
        Assert.Single((await _store.GetItemsAsync(Restaurant, Ct))!);
        Assert.Equal(MenuErrors.Unavailable.Code, (await _store.GetStateAsync(Restaurant, Ct))!.LastError);
    }

    [Fact]
    public async Task FailedFirstRead_LeavesTheMenuUnread_SoNoOffers()
    {
        _toast.Menu = Result<ToastMenu>.Failure(MenuErrors.NotPublished);

        var result = await Sync().SyncAsync(Settings, Ct);

        Assert.Equal(MenuErrors.NotPublished, result.Error);
        Assert.Null(await _store.GetItemsAsync(Restaurant, Ct));
        Assert.Equal(0, _store.Replacements);
    }

    [Fact]
    public async Task AfterAFailedFirstRead_TheMenuIsReadEvenIfMetadataIsUnchanged()
    {
        _toast.Menu = Result<ToastMenu>.Failure(MenuErrors.Unavailable);
        await Sync().SyncAsync(Settings, Ct);
        _toast.Menu = Result<ToastMenu>.Success(new ToastMenu("v1", [Item("steak")]));

        var result = await Sync().SyncAsync(Settings, Ct);

        Assert.True(result.IsUpdated);
    }

    private static MenuItemTags Item(string name, params string[] tags) => new(new MenuItemKey(name, "g"), name, tags);

    private MenuSync Sync() => new(_toast, _store, _clock);
}
