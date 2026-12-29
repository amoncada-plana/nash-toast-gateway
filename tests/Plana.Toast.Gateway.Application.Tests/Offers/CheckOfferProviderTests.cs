using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Loyalty;
using Plana.Toast.Gateway.Application.Offers;
using Plana.Toast.Gateway.Application.Players;
using Plana.Toast.Gateway.Application.Ports.Menus;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Application.Tests.Loyalty;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;
using Plana.Toast.Gateway.Tests.Shared;

namespace Plana.Toast.Gateway.Application.Tests.Offers;

/// <summary>
/// LOYALTY_INQUIRE offers (D-38; UC-02, UC-03). The dinner: steak $40 and dessert $10 are food, wine $20 is not. The player
/// has 12,500 points at 100 per dollar ($125.00) and $45.00 comps.
/// </summary>
public sealed class CheckOfferProviderTests
{
    private const string Food = "group-food";
    private const string Drinks = "group-drinks";

    private readonly Menus _menus = new();
    private readonly Limits _limits = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task UntaggedMenu_OffersBoth_AsCheckDiscounts_UpToBalanceAndCheck()
    {
        var result = await OffersAsync(Dinner());

        Assert.Equal(2, result.MaxRedemptions); // D-32: room for both
        var comps = Offer(result, OfferKinds.CompsIdentifier);
        var points = Offer(result, OfferKinds.PointsIdentifier);
        Assert.Equal(45.00m, comps.Amount); // comps balance
        Assert.Equal(70.00m, points.Amount); // whole check; less than $125 of points
        Assert.All(result.Offers, o =>
        {
            Assert.Equal(OfferSelectionType.Check, o.SelectionType);
            Assert.True(o.Applicable);
            Assert.False(string.IsNullOrWhiteSpace(o.Name));
        });
        Assert.Null(result.Applied);
        Assert.Null(result.Rejected);
    }

    [Fact]
    public async Task TaggedMenu_OnlyTaggedItemsCount()
    {
        _menus.Eligibility = new MenuEligibility(
            new HashSet<MenuItemKey> { new("wine", Drinks) },
            new HashSet<MenuItemKey> { new("steak", Food), new("dessert", Food) });
        var player = InMemoryPlayerLookup.Player() with { Comps = Account(100m) };

        var result = await OffersAsync(Dinner(), player);

        Assert.Equal(50.00m, Offer(result, OfferKinds.CompsIdentifier).Amount);
        Assert.Equal(20.00m, Offer(result, OfferKinds.PointsIdentifier).Amount);
    }

    [Fact]
    public async Task MenuNeverRead_NoOffers_AndRejectsWhatWasSubmitted()
    {
        _menus.Eligibility = null;

        var result = await OffersAsync(Dinner(), redemptions: Redeem(OfferKinds.CompsIdentifier, 10m, "d1"));

        AssertNothingOffered(result);
        Assert.Single(result.Rejected!);
    }

    [Fact]
    public async Task SearchedPlayer_NeverGetsOffers()
    {
        var result = await OffersAsync(Dinner(), method: PlayerLookupMethod.Search);

        AssertNothingOffered(result);
    }

    [Fact]
    public async Task NoCheck_NoOffers()
    {
        var result = await OffersAsync(check: null);

        AssertNothingOffered(result);
    }

    [Fact]
    public async Task PrivatePlayer_StillGetsOffers()
    {
        var result = await OffersAsync(Dinner(), InMemoryPlayerLookup.Player() with { IsPrivate = true }); // D-51

        Assert.Equal(2, result.Offers.Count);
    }

    [Fact]
    public async Task AppliedComps_StayApplied_AndReduceThePointsOffer()
    {
        var redemption = Redeem(OfferKinds.CompsIdentifier, 45m, "d1");

        var result = await OffersAsync(Dinner(OurDiscount("d1", 45m)), redemptions: redemption);

        Assert.Equal([redemption], result.Applied!);
        Assert.Null(result.Rejected);
        Assert.Equal(25.00m, Offer(result, OfferKinds.PointsIdentifier).Amount); // $70 − $45: together never above the check
        Assert.Equal(45.00m, Offer(result, OfferKinds.CompsIdentifier).Amount); // unchanged by our own discount (D-50)
    }

    [Fact]
    public async Task BothApplied_TheSecondIsCheckedAgainstWhatIsLeft()
    {
        var comps = Redeem(OfferKinds.CompsIdentifier, 45m, "d1");
        var points = Redeem(OfferKinds.PointsIdentifier, 70m, "d2");

        var result = await OffersAsync(Dinner(OurDiscount("d1", 45m), OurDiscount("d2", 25m)), redemptions: [comps, points]);

        Assert.Equal([comps], result.Applied!);
        var rejected = Assert.Single(result.Rejected!);
        Assert.Same(points, rejected.Redemption);
        Assert.Equal(CheckOfferProvider.TooHigh, rejected.Message);
    }

    [Fact]
    public async Task AmountAboveTheOffer_IsRejected_EvenByAFractionOfACent()
    {
        var result = await OffersAsync(Dinner(), redemptions: Redeem(OfferKinds.CompsIdentifier, 45.001m, "d1"));

        Assert.Null(result.Applied);
        Assert.Equal(CheckOfferProvider.TooHigh, Assert.Single(result.Rejected!).Message);
    }

    [Fact]
    public async Task SameOfferTwice_TheSecondIsRejected()
    {
        var result = await OffersAsync(
            Dinner(), redemptions: [Redeem(OfferKinds.CompsIdentifier, 10m, "d1"), Redeem(OfferKinds.CompsIdentifier, 10m, "d2")]);

        Assert.Single(result.Applied!);
        Assert.Equal(CheckOfferProvider.AlreadyApplied, Assert.Single(result.Rejected!).Message);
    }

    [Theory]
    [InlineData("SOMEONE_ELSES_OFFER", 10)]
    [InlineData(OfferKinds.CompsIdentifier, 0)]
    [InlineData(OfferKinds.CompsIdentifier, -5)]
    public async Task UnknownOfferOrNoAmount_IsRejected(string identifier, decimal amount)
    {
        var result = await OffersAsync(Dinner(), redemptions: Redeem(identifier, amount, "d1"));

        Assert.Equal(CheckOfferProvider.NotAvailable, Assert.Single(result.Rejected!).Message);
    }

    [Fact]
    public async Task Limits_CapTheOffer()
    {
        _limits.Comps = Result<OfferLimits>.Success(new OfferLimits(PerTransaction: null, RemainingToday: Money.FromDollars(20m)));
        _limits.Points = Result<OfferLimits>.Success(new OfferLimits(PerTransaction: Money.FromDollars(30m), RemainingToday: null));

        var result = await OffersAsync(Dinner());

        Assert.Equal(20.00m, Offer(result, OfferKinds.CompsIdentifier).Amount);
        Assert.Equal(30.00m, Offer(result, OfferKinds.PointsIdentifier).Amount);
    }

    [Fact]
    public async Task DailyLimitUsedUp_NoCompsOffer()
    {
        _limits.Comps = Result<OfferLimits>.Success(new OfferLimits(null, Money.Zero));

        var result = await OffersAsync(Dinner());

        Assert.Equal([OfferKinds.PointsIdentifier], result.Offers.Select(o => o.Identifier));
        Assert.Equal(1, result.MaxRedemptions);
    }

    [Fact]
    public async Task LimitUnreadable_NoOfferOfThatKind_AndItsRedemptionIsRejected()
    {
        _limits.Comps = Result<OfferLimits>.Failure(PlayerErrors.SystemUnavailable);

        var result = await OffersAsync(Dinner(), redemptions: Redeem(OfferKinds.CompsIdentifier, 10m, "d1"));

        Assert.Equal([OfferKinds.PointsIdentifier], result.Offers.Select(o => o.Identifier));
        Assert.Equal(CheckOfferProvider.NotAvailable, Assert.Single(result.Rejected!).Message);
    }

    [Fact]
    public async Task NoValidPointsRate_NoPointsOffer()
    {
        var result = await OffersAsync(Dinner(), InMemoryPlayerLookup.Player() with { PointsPerDollar = null });

        Assert.Equal([OfferKinds.CompsIdentifier], result.Offers.Select(o => o.Identifier));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-12.5)]
    public async Task NoCompsToSpend_NoCompsOffer(decimal balance)
    {
        var result = await OffersAsync(Dinner(), InMemoryPlayerLookup.Player() with { Comps = Account(balance) });

        Assert.Equal([OfferKinds.PointsIdentifier], result.Offers.Select(o => o.Identifier));
    }

    [Fact]
    public async Task FrozenOrMissingAccount_NoOfferOfThatKind()
    {
        var player = InMemoryPlayerLookup.Player() with { Comps = Account(45m) with { IsFrozen = true }, Points = null };

        var result = await OffersAsync(Dinner(), player);

        AssertNothingOffered(result);
    }

    [Fact]
    public async Task PointsOffer_IsRoundedDownToWholeCents()
    {
        // 12,345 points at 100 per dollar = $123.45; the check is bigger, so the balance is the offer.
        var player = InMemoryPlayerLookup.Player() with { Points = Account(12_345.9m) };
        var check = new Check { Selections = [Item("steak", Food, 200m)] };

        var result = await OffersAsync(check, player);

        Assert.Equal(123.45m, Offer(result, OfferKinds.PointsIdentifier).Amount);
    }

    [Fact]
    public async Task Inquire_ReturnsTheOffers_ThroughTheHandler()
    {
        var kit = new LoyaltyTestKit(offers: new CheckOfferProvider(_menus, _limits));

        var response = (await kit.SendAsync(LoyaltyTransactionType.LoyaltyInquire, new LoyaltyTransaction
        {
            CheckTransactionInformation = new TransactionInformationCheck { LoyaltyIdentifier = LoyaltyTestKit.Card, Check = Dinner() },
        })).Value;

        Assert.Equal(2, response.CheckResponse!.RedemptionLimit!.MaxRedemptions);
        Assert.Equal(
            [OfferKinds.CompsIdentifier, OfferKinds.PointsIdentifier],
            response.CheckResponse.Offers!.Select(o => o.Identifier));
        Assert.Equal(LoyaltyTestKit.RestaurantExternalId, _menus.AskedFor);
    }

    private static void AssertNothingOffered(LoyaltyOffers result)
    {
        Assert.Empty(result.Offers);
        Assert.Equal(0, result.MaxRedemptions);
        Assert.Null(result.Applied);
    }

    private static Offer Offer(LoyaltyOffers result, string identifier) => Assert.Single(result.Offers, o => o.Identifier == identifier);

    private static PlayerAccountBalance Account(decimal balance) => new(balance, IsFrozen: false, IsPinProtected: false);

    private static Redemption Redeem(string identifier, decimal amount, string discountGuid) =>
        new() { Identifier = identifier, Amount = amount, AppliedDiscountGuid = discountGuid };

    private static AppliedDiscount OurDiscount(string guid, decimal amount) =>
        new() { Guid = guid, DiscountAmount = amount, ProcessingState = "APPLIED" };

    private static Selection Item(string item, string group, decimal gross) => new()
    {
        Guid = "sel-" + item,
        Item = new ConfigReference { Guid = item },
        ItemGroup = new ConfigReference { Guid = group },
        Quantity = 1,
        PreDiscountPrice = gross,
        Price = gross,
    };

    private static Check Dinner(params AppliedDiscount[] checkDiscounts) => new()
    {
        Guid = "check-1",
        Selections = [Item("steak", Food, 40m), Item("wine", Drinks, 20m), Item("dessert", Food, 10m)],
        AppliedDiscounts = checkDiscounts,
    };

    private Task<LoyaltyOffers> OffersAsync(
        Check? check,
        PlayerSnapshot? player = null,
        PlayerLookupMethod method = PlayerLookupMethod.Card,
        params Redemption[] redemptions)
    {
        var kit = new LoyaltyTestKit();
        var request = new LoyaltyRequest(kit.Property, LoyaltyTestKit.RestaurantExternalId, LoyaltyTestKit.TransactionGuid, new LoyaltyTransaction
        {
            CheckTransactionInformation = new TransactionInformationCheck
            {
                LoyaltyIdentifier = LoyaltyTestKit.Card,
                Check = check,
                Redemptions = redemptions.Length > 0 ? redemptions : null,
            },
        });
        return new CheckOfferProvider(_menus, _limits)
            .GetOffersAsync(new IdentifiedPlayer(player ?? InMemoryPlayerLookup.Player(), method), request, Ct);
    }

    private sealed class Menus : IMenuEligibilitySource
    {
        public MenuEligibility? Eligibility { get; set; } = MenuEligibility.Untagged;

        public string? AskedFor { get; private set; }

        public Task<MenuEligibility?> FindAsync(string restaurantExternalId, CancellationToken cancellationToken)
        {
            AskedFor = restaurantExternalId;
            return Task.FromResult(Eligibility);
        }
    }

    private sealed class Limits : IOfferLimitSource
    {
        public Result<OfferLimits> Points { get; set; } = Result<OfferLimits>.Success(OfferLimits.None);

        public Result<OfferLimits> Comps { get; set; } = Result<OfferLimits>.Success(OfferLimits.None);

        public Task<Result<OfferLimits>> GetAsync(
            IdentifiedPlayer player, PropertySettings property, PlayerAccountKind kind, CancellationToken cancellationToken) =>
            Task.FromResult(kind == PlayerAccountKind.Points ? Points : Comps);
    }
}
