using System.Collections.Frozen;

using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Offers;
using Plana.Toast.Gateway.Application.Players;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Application.Tests.Loyalty;
using Plana.Toast.Gateway.Tests.Shared;

namespace Plana.Toast.Gateway.Application.Tests.Offers;

/// <summary>
/// The gateway's own limits (D-48, D-49): per property and club rank, per transaction and per gaming day, with today's
/// spending read from the player system. The player is rank Gold, 100 points per dollar; accounts 16 Points, 17 Comps.
/// </summary>
public sealed class ConfiguredOfferLimitsTests
{
    private readonly LoyaltyTestKit _kit = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task NothingConfigured_NoLimit_AndNothingRead()
    {
        var limits = await GetAsync(PlayerAccountKind.Comps);

        Assert.Equal(OfferLimits.None, limits.Value);
        Assert.Equal(0, _kit.Players.SpendingReads);
    }

    [Fact]
    public async Task DailyCompsLimit_LessWhatWasSpentToday()
    {
        Configure(comps: new AccountLimits { Default = new AccountLimit(PerTransaction: null, Daily: 500m) });
        _kit.Players.SpentToday["17"] = 120.25m;

        var limits = (await GetAsync(PlayerAccountKind.Comps)).Value;

        Assert.Null(limits.PerTransaction);
        Assert.Equal(Money.FromDollars(379.75m), limits.RemainingToday);
    }

    [Fact]
    public async Task SpentMoreThanTheLimit_NothingRemains()
    {
        Configure(comps: new AccountLimits { Default = new AccountLimit(null, 500m) });
        _kit.Players.SpentToday["17"] = 650m;

        var limits = (await GetAsync(PlayerAccountKind.Comps)).Value;

        Assert.Equal(Money.Zero, limits.RemainingToday);
    }

    [Fact]
    public async Task PerTransactionOnly_DoesNotReadSpending()
    {
        Configure(comps: new AccountLimits { Default = new AccountLimit(PerTransaction: 300m, Daily: null) });

        var limits = (await GetAsync(PlayerAccountKind.Comps)).Value;

        Assert.Equal(Money.FromDollars(300m), limits.PerTransaction);
        Assert.Null(limits.RemainingToday);
        Assert.Equal(0, _kit.Players.SpendingReads);
    }

    [Fact]
    public async Task RankValue_OverridesTheDefault_FieldByField()
    {
        Configure(comps: new AccountLimits
        {
            Default = new AccountLimit(PerTransaction: 100m, Daily: 500m),
            ByRank = Ranks(("gold", new AccountLimit(PerTransaction: 250m, Daily: null))),
        });

        var gold = (await GetAsync(PlayerAccountKind.Comps, "Gold")).Value;
        var other = (await GetAsync(PlayerAccountKind.Comps, "Evergreen")).Value;
        var none = (await GetAsync(PlayerAccountKind.Comps, rank: null)).Value;

        Assert.Equal(new OfferLimits(Money.FromDollars(250m), Money.FromDollars(500m)), gold); // rank name is not case sensitive
        Assert.Equal(new OfferLimits(Money.FromDollars(100m), Money.FromDollars(500m)), other);
        Assert.Equal(other, none);
    }

    [Fact]
    public async Task PointsLimits_AreInPoints_AndOfferedInDollars_RoundedDown()
    {
        Configure(points: new AccountLimits { Default = new AccountLimit(PerTransaction: 10_050m, Daily: 30_000m) });
        _kit.Players.SpentToday["16"] = 5_001m;

        var limits = (await GetAsync(PlayerAccountKind.Points)).Value;

        Assert.Equal(Money.FromDollars(100.50m), limits.PerTransaction);
        Assert.Equal(Money.FromDollars(249.99m), limits.RemainingToday); // 24,999 points
    }

    [Fact]
    public async Task PointsLimit_WithoutAValidRate_IsAFailure()
    {
        Configure(points: new AccountLimits { Default = new AccountLimit(PerTransaction: 10_000m, Daily: null) });
        var player = InMemoryPlayerLookup.Player() with { PointsPerDollar = null };

        var limits = await new ConfiguredOfferLimits(_kit).GetAsync(
            new IdentifiedPlayer(player, PlayerLookupMethod.Card), _kit.Property, PlayerAccountKind.Points, Ct);

        Assert.Equal(ConfiguredOfferLimits.Unreadable, limits.Error);
    }

    [Fact]
    public async Task SpendingCannotBeRead_IsAFailure()
    {
        Configure(comps: new AccountLimits { Default = new AccountLimit(null, 500m) });
        _kit.Players.SpendingIsDown = true;

        var limits = await GetAsync(PlayerAccountKind.Comps);

        Assert.Equal(ConfiguredOfferLimits.Unreadable, limits.Error);
    }

    [Fact]
    public async Task DailyLimit_WithoutAnAccountKey_IsAFailure()
    {
        Configure(comps: new AccountLimits { Default = new AccountLimit(null, 500m) });
        var player = InMemoryPlayerLookup.Player() with { Comps = new PlayerAccountBalance(45m, IsFrozen: false, IsPinProtected: false) };

        var limits = await new ConfiguredOfferLimits(_kit).GetAsync(
            new IdentifiedPlayer(player, PlayerLookupMethod.Card), _kit.Property, PlayerAccountKind.Comps, Ct);

        Assert.Equal(ConfiguredOfferLimits.Unreadable, limits.Error);
    }

    private void Configure(AccountLimits? points = null, AccountLimits? comps = null) =>
        _kit.Property = _kit.Property with
        {
            PointsLimits = points ?? AccountLimits.None,
            CompsLimits = comps ?? AccountLimits.None,
        };

    private Task<Result<OfferLimits>> GetAsync(PlayerAccountKind kind, string? rank = "Gold") =>
        new ConfiguredOfferLimits(_kit).GetAsync(
            new IdentifiedPlayer(InMemoryPlayerLookup.Player() with { RankName = rank }, PlayerLookupMethod.Card),
            _kit.Property, kind, Ct);

    private static FrozenDictionary<string, AccountLimit> Ranks(params (string Rank, AccountLimit Limit)[] ranks) =>
        ranks.ToFrozenDictionary(r => r.Rank, r => r.Limit, StringComparer.OrdinalIgnoreCase);
}
