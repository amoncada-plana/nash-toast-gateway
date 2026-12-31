using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Ledger;
using Plana.Toast.Gateway.Application.Loyalty;
using Plana.Toast.Gateway.Application.Offers;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;
using Plana.Toast.Gateway.Tests.Shared;

namespace Plana.Toast.Gateway.Application.Tests.Loyalty;

/// <summary>
/// UC-02 / UC-03 acceptance (P1.8.8): LOYALTY_INQUIRE then LOYALTY_REDEEM through the real offer rules, the real limits
/// (<see cref="ConfiguredOfferLimits"/>, D-54) and the REDEEM pipeline, on the in-memory player system and ledger. The player
/// has 12,500 points at 100 per dollar ($125.00) and $45.00 comps; account keys 16 (Points) and 17 (Comps).
/// </summary>
public sealed class PayWithPointsAndCompsAcceptanceTests
{
    private const string CompsDiscount = "discount-comps";
    private const string PointsDiscount = "discount-points";

    private readonly InMemoryMenuEligibility _menus = new();

    [Fact]
    public async Task OneCheck_CompsPointsAndCard_UC03Example()
    {
        // UC-03: $100 check, $25 comps, $10 points, $65 by card. Tax is on the check but never in the offers (D-45).
        var kit = Kit();
        var check = Check(100m, tax: 8m);

        var offers = await InquireAsync(kit, check);
        Assert.Equal(45.00m, Offer(offers, OfferKinds.CompsIdentifier)); // comps balance
        Assert.Equal(100.00m, Offer(offers, OfferKinds.PointsIdentifier)); // the eligible total, not the total with tax

        var response = await RedeemAsync(kit, check, Comps(25m), Points(10m));

        Assert.Equal(2, response.CheckResponse!.AppliedRedemptions!.Count);
        Assert.Null(response.CheckResponse.RejectedRedemptions);
        Assert.Equal(25.00m, Assert.Single(kit.Postings.Sent, p => p.Amount.Account == PlayerAccountKind.Comps).Amount.Units);
        Assert.Equal(1_000m, Assert.Single(kit.Postings.Sent, p => p.Amount.Account == PlayerAccountKind.Points).Amount.Units);
        AssertEveryDiscountHasOneDebit(kit, CompsDiscount, PointsDiscount);
    }

    [Fact]
    public async Task PointsAndComps_TogetherNeverExceedTheEligibleTotal()
    {
        var kit = Kit();
        var check = Check(70m);

        // With comps $45 applied, at most $25 of points is left on a $70 check.
        var offers = await InquireAsync(kit, check, Comps(45m));
        Assert.Equal(25.00m, Offer(offers, OfferKinds.PointsIdentifier));

        var response = await RedeemAsync(kit, check, Comps(45m), Points(30m));

        Assert.Equal(CompsDiscount, Assert.Single(response.CheckResponse!.AppliedRedemptions!).AppliedDiscountGuid);
        var rejected = Assert.Single(response.CheckResponse.RejectedRedemptions!);
        Assert.Equal(PointsDiscount, rejected.Redemption!.AppliedDiscountGuid);
        Assert.Equal(CheckOfferProvider.TooHigh, rejected.Message);
        Assert.Equal(PlayerAccountKind.Comps, Assert.Single(kit.Postings.Sent).Amount.Account);
    }

    [Fact]
    public async Task PointsPayPartOfTheCheck_UpToTheBalance()
    {
        var kit = Kit(InMemoryPlayerLookup.Player() with { Points = Balance(4_000m, "16") }); // $40.00 of points
        var check = Check(70m);

        Assert.Equal(40.00m, Offer(await InquireAsync(kit, check), OfferKinds.PointsIdentifier));

        var response = await RedeemAsync(kit, check, Points(40m));

        Assert.Single(response.CheckResponse!.AppliedRedemptions!);
        Assert.Equal(4_000m, Assert.Single(kit.Postings.Sent).Amount.Units);
    }

    [Fact]
    public async Task PointsBalanceDropped_BeforePayment_NothingPosted()
    {
        // D-36: OASIS allows a negative balance, so the gateway checks again before posting.
        var kit = Kit();
        var check = Check(70m);
        Assert.Equal(70.00m, Offer(await InquireAsync(kit, check), OfferKinds.PointsIdentifier));
        kit.Players.Add(LoyaltyTestKit.Card, InMemoryPlayerLookup.Player() with { Points = Balance(2_000m, "16") });

        var response = await RedeemAsync(kit, check, Points(70m));

        Assert.Equal(CheckOfferProvider.TooHigh, Assert.Single(response.CheckResponse!.RejectedRedemptions!).Message);
        Assert.Empty(kit.Postings.Sent);
        Assert.Empty(kit.Ledger.Entries);
    }

    [Fact]
    public async Task AccountFrozen_AtPaymentTime_EverythingRejected_NothingPosted()
    {
        // A frozen account refuses the player (UC-01), so every redemption is rejected (D-52 (4), UC-02 A6).
        var kit = Kit();
        var check = Check(70m);
        kit.Players.Add(LoyaltyTestKit.Card, InMemoryPlayerLookup.Player() with
        {
            Comps = new PlayerAccountBalance(45m, IsFrozen: true, IsPinProtected: false) { AccountKey = "17" },
        });

        var response = await RedeemAsync(kit, check, Comps(45m), Points(25m));

        Assert.Equal(LoyaltyTransactionStatus.Accept, response.TransactionStatus);
        Assert.Equal(2, response.CheckResponse!.RejectedRedemptions!.Count);
        Assert.Null(response.CheckResponse.AppliedRedemptions);
        Assert.Empty(kit.Postings.Sent);
        Assert.Empty(kit.Ledger.Entries);
    }

    [Fact]
    public async Task CheckChanged_TheNextInquireRecalculates()
    {
        var kit = Kit();

        Assert.Equal(45.00m, Offer(await InquireAsync(kit, Check(70m)), OfferKinds.CompsIdentifier));
        Assert.Equal(30.00m, Offer(await InquireAsync(kit, Check(30m)), OfferKinds.CompsIdentifier)); // an item was removed
    }

    [Fact]
    public async Task DailyCompsLimit_CapsTheOffer_AndIsCheckedAgainBeforePosting()
    {
        // The Nash: comps $500 per gaming day (D-49, D-54); the player already took $480 today, anywhere in the casino.
        var kit = Kit(limits: p => p with { CompsLimits = new AccountLimits { Default = new AccountLimit(null, 500m) } });
        kit.Players.SpentToday["17"] = 480m;
        var check = Check(70m);

        Assert.Equal(20.00m, Offer(await InquireAsync(kit, check), OfferKinds.CompsIdentifier));

        var over = await RedeemAsync(kit, check, Comps(45m));
        Assert.Equal(CheckOfferProvider.TooHigh, Assert.Single(over.CheckResponse!.RejectedRedemptions!).Message);
        Assert.Equal(LoyaltyTransactionStatus.Accept, over.TransactionStatus); // D-06: still ACCEPT
        Assert.Empty(kit.Postings.Sent);

        kit.NextTransactionGuid = "33333333-3333-3333-3333-333333333333";
        var within = await RedeemAsync(kit, check, Comps(20m));
        Assert.Single(within.CheckResponse!.AppliedRedemptions!);
        Assert.Equal(20.00m, Assert.Single(kit.Postings.Sent).Amount.Units);
    }

    [Fact]
    public async Task DailyLimitUsedUp_NoCompsOffer_PointsStillOffered()
    {
        var kit = Kit(limits: p => p with { CompsLimits = new AccountLimits { Default = new AccountLimit(null, 500m) } });
        kit.Players.SpentToday["17"] = 500m;

        var offers = await InquireAsync(kit, Check(70m));

        Assert.Null(Offer(offers, OfferKinds.CompsIdentifier));
        Assert.Equal(70.00m, Offer(offers, OfferKinds.PointsIdentifier));
    }

    [Fact]
    public async Task SpendingCannotBeRead_NoCompsOffer_AndNothingPosted()
    {
        // D-51 (4): never an offer without its limit.
        var kit = Kit(limits: p => p with { CompsLimits = new AccountLimits { Default = new AccountLimit(null, 500m) } });
        kit.Players.SpendingIsDown = true;
        var check = Check(70m);

        Assert.Null(Offer(await InquireAsync(kit, check), OfferKinds.CompsIdentifier));

        var response = await RedeemAsync(kit, check, Comps(10m));
        Assert.Single(response.CheckResponse!.RejectedRedemptions!);
        Assert.Empty(kit.Postings.Sent);
    }

    [Fact]
    public async Task PointsLimit_PerTransactionAndRank_CapsThePointsOffer()
    {
        // UC-02 A4c: Gold players may use at most 1,500 points ($15.00) per transaction.
        var kit = Kit(
            InMemoryPlayerLookup.Player() with { RankName = "Gold" },
            p => p with
            {
                PointsLimits = new AccountLimits
                {
                    ByRank = new Dictionary<string, AccountLimit>(StringComparer.OrdinalIgnoreCase) { ["Gold"] = new(1_500m, null) },
                },
            });
        var check = Check(70m);

        Assert.Equal(15.00m, Offer(await InquireAsync(kit, check), OfferKinds.PointsIdentifier));

        var response = await RedeemAsync(kit, check, Points(25m));
        Assert.Equal(CheckOfferProvider.TooHigh, Assert.Single(response.CheckResponse!.RejectedRedemptions!).Message);
        Assert.Empty(kit.Postings.Sent);
        Assert.Equal(0, kit.Players.SpendingReads); // no daily limit: nothing read
    }

    [Fact]
    public async Task ResendAndTimeout_NeverPostTwice()
    {
        var kit = Kit();
        var check = Check(70m);
        kit.Postings.LosesAnswers = true; // OASIS posts, the answer is lost; the lookup finds it (D-46)

        var first = await RedeemAsync(kit, check, Comps(45m), Points(25m));
        kit.Postings.LosesAnswers = false;
        var resend = await RedeemAsync(kit, check, Comps(45m), Points(25m));

        Assert.Equal(2, first.CheckResponse!.AppliedRedemptions!.Count);
        Assert.Equivalent(first, resend, strict: true);
        Assert.Equal(2, kit.Postings.Sent.Count);
        AssertEveryDiscountHasOneDebit(kit, CompsDiscount, PointsDiscount);
    }

    private LoyaltyTestKit Kit(PlayerSnapshot? player = null, Func<PropertySettings, PropertySettings>? limits = null)
    {
        var kit = new LoyaltyTestKit(player, players => new CheckOfferProvider(_menus, new ConfiguredOfferLimits(players)));
        if (limits is not null)
        {
            kit.Property = limits(kit.Property);
        }

        return kit;
    }

    private static void AssertEveryDiscountHasOneDebit(LoyaltyTestKit kit, params string[] discounts)
    {
        foreach (var discount in discounts)
        {
            var entry = Assert.Single(kit.Ledger.Added, e => e.AppliedDiscountGuid == discount);
            var stored = Assert.Single(kit.Ledger.Entries, e => e.IdempotencyKey == entry.IdempotencyKey);
            Assert.Equal(LedgerEntryStatus.Posted, stored.Status);
            Assert.False(string.IsNullOrEmpty(stored.ProviderTransactionId));
        }

        Assert.Equal(kit.Ledger.Entries.Count, kit.Ledger.Entries.Select(e => e.ProviderTransactionId).Distinct().Count());
    }

    private static async Task<LoyaltyTransactionResponse> InquireAsync(LoyaltyTestKit kit, Check check, params Redemption[] applied) =>
        (await kit.SendAsync(LoyaltyTransactionType.LoyaltyInquire, Transaction(check, applied))).Value;

    private static async Task<LoyaltyTransactionResponse> RedeemAsync(LoyaltyTestKit kit, Check check, params Redemption[] redemptions) =>
        (await kit.SendAsync(LoyaltyTransactionType.LoyaltyRedeem, Transaction(check, redemptions))).Value;

    private static LoyaltyTransaction Transaction(Check check, Redemption[] redemptions) => new()
    {
        CheckTransactionInformation = new TransactionInformationCheck
        {
            LoyaltyIdentifier = LoyaltyTestKit.Card,
            OrderGuid = "order-1",
            Check = check with
            {
                // As Toast sends it: our applied discounts are on the check.
                AppliedDiscounts =
                [
                    .. redemptions.Select(r => new AppliedDiscount { Guid = r.AppliedDiscountGuid, DiscountAmount = r.Amount, ProcessingState = "APPLIED" }),
                ],
            },
            Redemptions = redemptions,
        },
    };

    /// <summary>The offer amount of that kind; null when no applicable offer was returned.</summary>
    private static decimal? Offer(LoyaltyTransactionResponse response, string identifier) =>
        response.CheckResponse?.Offers?.FirstOrDefault(o => o.Identifier == identifier && o.Applicable == true)?.Amount;

    private static Check Check(decimal food, decimal tax = 0m) => new()
    {
        Guid = "check-1",
        DisplayNumber = "42",
        Amount = food,
        TaxAmount = tax,
        TotalAmount = food + tax,
        Selections =
        [
            new Selection
            {
                Guid = "sel-1",
                Item = new ConfigReference { Guid = "dinner" },
                ItemGroup = new ConfigReference { Guid = "group-1" },
                Quantity = 1,
                PreDiscountPrice = food,
                Price = food,
                Tax = tax,
            },
        ],
    };

    private static Redemption Comps(decimal amount) =>
        new() { Identifier = OfferKinds.CompsIdentifier, Amount = amount, AppliedDiscountGuid = CompsDiscount };

    private static Redemption Points(decimal amount) =>
        new() { Identifier = OfferKinds.PointsIdentifier, Amount = amount, AppliedDiscountGuid = PointsDiscount };

    private static PlayerAccountBalance Balance(decimal balance, string key) =>
        new(balance, IsFrozen: false, IsPinProtected: false) { AccountKey = key };
}
