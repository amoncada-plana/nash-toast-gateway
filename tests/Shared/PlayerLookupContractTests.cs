using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Tests.Shared;

/// <summary>Behavior every player-system adapter must share (D-18 §11, P1.1.4). Linked into each adapter's tests.</summary>
public abstract class PlayerLookupContractTests
{
    protected const string KnownCard = "123456789012345678";
    protected const string KnownPrintedNumber = "5550001";
    protected const string KnownPlayerKey = "900000601";
    protected const string KnownLastName = "Samplesurname";

    protected static PropertySettings Property { get; } = new()
    {
        Id = "nash",
        PlayerSystem = "ANY",
        KeyedAccountNumberAllowed = true,
        PointsAccountType = "1",
        CompsAccountType = "2",
        DebitTransactionType = "5",
        PointsEligibleTag = "Points eligible",
        CompsEligibleTag = "Comp eligible",
        BalanceDisplayTemplate = "{Comp} {Points}",
    };

    /// <summary>A system that knows one good player: 12,500 points and $45.00 comps.</summary>
    protected abstract IPlayerLookup WithKnownPlayer();

    /// <summary>A system that does not answer.</summary>
    protected abstract IPlayerLookup Unavailable();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Card_FindsPlayer_WithCardStateAndBalances()
    {
        var result = await WithKnownPlayer().FindByCardAsync(KnownCard, Property, Token);

        Assert.True(result.IsSuccess);
        Assert.Equal(KnownPlayerKey, result.Value.Player.PlayerKey);
        Assert.Equal(new PlayerCardStatus(IsActive: true, IsLost: false, IsExpired: false, IsPinProtected: false), result.Value.Card);
        Assert.Equal(12_500m, result.Value.Points?.Balance);
        Assert.Equal(45m, result.Value.Comps?.Balance);
        Assert.Equal(("16", "17"), (result.Value.Points?.AccountKey, result.Value.Comps?.AccountKey));
        Assert.True(result.Value.IsActive);
        Assert.False(result.Value.IsBarred);
    }

    [Fact]
    public async Task PrintedNumber_FindsPlayer()
    {
        var result = await WithKnownPlayer().FindByPrintedNumberAsync(KnownPrintedNumber, Property, Token);

        Assert.Equal(KnownPlayerKey, result.Value.Player.PlayerKey);
        Assert.Null(result.Value.Card);
    }

    [Fact]
    public async Task KnownPlayer_IsReadAgainByReference()
    {
        var lookup = WithKnownPlayer();
        var first = await lookup.FindByCardAsync(KnownCard, Property, Token);

        var again = await lookup.GetAsync(first.Value.Player, Property, Token);

        Assert.Equal(first.Value.Player, again.Value.Player);
        Assert.Equal(12_500m, again.Value.Points?.Balance);
    }

    [Fact]
    public async Task Search_ReturnsMatches()
    {
        var result = await WithKnownPlayer().SearchAsync(new PlayerSearchCriteria(null, KnownLastName, null, null), Property, Token);

        Assert.Equal(KnownPlayerKey, Assert.Single(result.Value).Player.PlayerKey);
    }

    [Fact]
    public async Task NoMatch_IsNotFound()
    {
        var lookup = WithKnownPlayer();

        Assert.Equal(PlayerErrors.NotFound, (await lookup.FindByCardAsync("999", Property, Token)).Error);
        Assert.Equal(PlayerErrors.NotFound, (await lookup.FindByPrintedNumberAsync("999", Property, Token)).Error);
        Assert.Equal(PlayerErrors.NotFound, (await lookup.SearchAsync(new PlayerSearchCriteria(null, "Nobody", null, null), Property, Token)).Error);
    }

    [Fact]
    public async Task SystemDown_IsAResult_NotAnException()
    {
        var lookup = Unavailable();

        Assert.Equal(PlayerErrors.SystemUnavailable, (await lookup.FindByCardAsync(KnownCard, Property, Token)).Error);
        Assert.Equal(PlayerErrors.SystemUnavailable, (await lookup.SearchAsync(new PlayerSearchCriteria(null, KnownLastName, null, null), Property, Token)).Error);
    }
}
