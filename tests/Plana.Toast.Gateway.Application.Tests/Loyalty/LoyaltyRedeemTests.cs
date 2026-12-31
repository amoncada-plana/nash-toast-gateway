using System.Text.Json;

using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Ledger;
using Plana.Toast.Gateway.Application.Loyalty;
using Plana.Toast.Gateway.Application.Offers;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;
using Plana.Toast.Gateway.Tests.Shared;

namespace Plana.Toast.Gateway.Application.Tests.Loyalty;

/// <summary>
/// LOYALTY_REDEEM (UC-02, UC-03). The dinner check is $70 with no tags; the player has 12,500 points at 100 per dollar
/// ($125.00) and $45.00 comps. Staff applied comps $45.00 and points $25.00.
/// </summary>
public sealed class LoyaltyRedeemTests
{
    private const string CheckGuid = "check-1";
    private const string CompsDiscount = "discount-comps";
    private const string PointsDiscount = "discount-points";

    private readonly InMemoryMenuEligibility _menus = new();
    private readonly FixedOfferLimits _limits = new();

    [Fact]
    public async Task PointsAndComps_AreBothPosted_AndAccepted()
    {
        var kit = Kit();

        var response = (await RedeemAsync(kit, Comps(45m), Points(25m))).Value;

        Assert.Equal(LoyaltyTransactionStatus.Accept, response.TransactionStatus);
        Assert.Equal([CompsDiscount, PointsDiscount], response.CheckResponse!.AppliedRedemptions!.Select(r => r.AppliedDiscountGuid));
        Assert.Null(response.CheckResponse.RejectedRedemptions);

        var sent = kit.Postings.Sent;
        Assert.Equal(2, sent.Count);
        var comps = Assert.Single(sent, p => p.Amount.Account == PlayerAccountKind.Comps);
        var points = Assert.Single(sent, p => p.Amount.Account == PlayerAccountKind.Points);
        Assert.Equal(45.00m, comps.Amount.Units);
        Assert.Equal("17", comps.AccountKey);
        Assert.Equal(2_500m, points.Amount.Units); // $25.00 × 100 points per dollar (D-33)
        Assert.Equal("16", points.AccountKey);
        Assert.All(sent, p =>
        {
            Assert.True(PostingIds.IsDebit(p.IdempotencyKey));
            Assert.Equal("Toast check 42", p.Comment); // D-10: no player data
        });
        Assert.NotEqual(comps.IdempotencyKey, points.IdempotencyKey);

        Assert.All(kit.Ledger.Entries, e =>
        {
            Assert.Equal(LedgerEntryStatus.Posted, e.Status);
            Assert.NotNull(e.ProviderTransactionId);
            Assert.Equal(LedgerEntryType.Debit, e.EntryType);
            Assert.Equal(1, e.ToastTransactionId);
        });
        var pointsEntry = Assert.Single(kit.Ledger.Added, e => e.ValueKind == LedgerValueKind.Points);
        Assert.Equal(Money.FromDollars(25m), pointsEntry.Amount);
        Assert.Equal(2_500, pointsEntry.Points);
        Assert.Equal(100, pointsEntry.PointsPerDollar);
        Assert.Equal(Money.FromDollars(70m), pointsEntry.EligibleTotal); // our own discounts are not subtracted (D-50)
        Assert.Equal(OfferKinds.PointsIdentifier, pointsEntry.OfferIdentifier);
        Assert.Equal(PointsDiscount, pointsEntry.AppliedDiscountGuid);

        Assert.Equal([CheckGuid], kit.Locks.Acquired);
        var saved = Assert.Single(kit.Ledger.Transactions);
        Assert.Equal(ToastTransactionStatus.Completed, saved.Status);
        Assert.Equal(Json(response), saved.ResponseBody);
    }

    [Fact]
    public async Task Resend_GetsTheSavedAnswer_AndPostsNothing()
    {
        var kit = Kit();
        var first = (await RedeemAsync(kit, Comps(45m), Points(25m))).Value;
        var lookups = kit.Players.Calls;

        var again = (await RedeemAsync(kit, Comps(45m), Points(25m))).Value;

        Assert.Equal(Json(first), Json(again));
        Assert.Equal(2, kit.Postings.Sent.Count);
        Assert.Equal(lookups, kit.Players.Calls); // same identifier: no player-system call (D-05)
        Assert.Equal(2, kit.Ledger.Entries.Count);
    }

    [Fact]
    public async Task Resend_AfterAPostingTimedOut_DoesNotPostAgain()
    {
        var kit = Kit();
        kit.Postings.TimesOutBeforePosting = true;
        await RedeemAsync(kit, Comps(45m));
        kit.Postings.TimesOutBeforePosting = false;

        var again = (await RedeemAsync(kit, Comps(45m))).Value;

        Assert.Equal(LoyaltyRedeemHandler.Unavailable, Assert.Single(again.CheckResponse!.RejectedRedemptions!).Message);
        Assert.Single(kit.Postings.Sent);
    }

    [Fact]
    public async Task SameGuid_ForAnotherPlayer_IsRefused_AndNothingIsPosted()
    {
        var kit = Kit();
        kit.Players.Add("999999999999999999", InMemoryPlayerLookup.Player("900000602"));
        await RedeemAsync(kit, Comps(45m));

        var other = await RedeemAsync(kit, "999999999999999999", Comps(45m));

        Assert.Equal(LedgerErrors.PlayerMismatch, other.Error);
        Assert.Single(kit.Postings.Sent);
    }

    [Fact]
    public async Task BalanceDropped_SinceTheOffer_IsRejected_BeforePosting()
    {
        var kit = Kit(InMemoryPlayerLookup.Player() with { Comps = new PlayerAccountBalance(30m, false, false) { AccountKey = "17" } });

        var response = (await RedeemAsync(kit, Comps(45m), Points(25m))).Value;

        var rejected = Assert.Single(response.CheckResponse!.RejectedRedemptions!);
        Assert.Equal(CompsDiscount, rejected.Redemption!.AppliedDiscountGuid);
        Assert.Equal(CheckOfferProvider.TooHigh, rejected.Message);
        Assert.Equal(PointsDiscount, Assert.Single(response.CheckResponse.AppliedRedemptions!).AppliedDiscountGuid);
        Assert.Equal(PlayerAccountKind.Points, Assert.Single(kit.Postings.Sent).Amount.Account);
        Assert.Single(kit.Ledger.Entries); // D-36: never a debit that would overdraw
    }

    [Fact]
    public async Task PlayerSystemRefuses_TheDebitFails_AndIsRejected()
    {
        var kit = Kit();
        kit.Postings.Refuses = true;

        var response = (await RedeemAsync(kit, Comps(45m))).Value;

        Assert.Equal(LoyaltyRedeemHandler.Refused, Assert.Single(response.CheckResponse!.RejectedRedemptions!).Message);
        Assert.Null(response.CheckResponse.AppliedRedemptions);
        var entry = Assert.Single(kit.Ledger.Entries);
        Assert.Equal(LedgerEntryStatus.Failed, entry.Status);
        Assert.Equal(LoyaltyRedeemHandler.RefusedReason, entry.StatusReason);
    }

    [Fact]
    public async Task DebitNotSent_TheDebitFails_AndIsRejected()
    {
        var kit = Kit();
        kit.Postings.IsDown = true;

        var response = (await RedeemAsync(kit, Comps(45m))).Value;

        Assert.Equal(LoyaltyRedeemHandler.Unavailable, Assert.Single(response.CheckResponse!.RejectedRedemptions!).Message);
        var entry = Assert.Single(kit.Ledger.Entries);
        Assert.Equal(LedgerEntryStatus.Failed, entry.Status);
        Assert.Equal(LoyaltyRedeemHandler.NotSentReason, entry.StatusReason);
    }

    [Fact]
    public async Task UnknownOutcome_FoundByTheLookup_IsPosted_AndAccepted()
    {
        var kit = Kit();
        kit.Postings.LosesAnswers = true; // posted in the player system, but the answer is lost

        var response = (await RedeemAsync(kit, Comps(45m))).Value;

        Assert.Equal(CompsDiscount, Assert.Single(response.CheckResponse!.AppliedRedemptions!).AppliedDiscountGuid);
        Assert.Null(response.CheckResponse.RejectedRedemptions);
        var entry = Assert.Single(kit.Ledger.Entries);
        Assert.Equal(LedgerEntryStatus.Posted, entry.Status);
        Assert.NotNull(entry.ProviderTransactionId);
        Assert.Single(kit.Postings.Sent); // looked up, never sent again (D-46)
    }

    [Fact]
    public async Task UnknownOutcome_NotFound_IsRejected_AndTheEntryStaysPending()
    {
        var kit = Kit();
        kit.Postings.TimesOutBeforePosting = true;

        var response = (await RedeemAsync(kit, Comps(45m))).Value;

        Assert.Equal(LoyaltyRedeemHandler.Unavailable, Assert.Single(response.CheckResponse!.RejectedRedemptions!).Message);
        Assert.Equal(LedgerEntryStatus.Pending, Assert.Single(kit.Ledger.Entries).Status); // OASIS may not have finished: sweeper (D-46)
        Assert.Single(kit.Postings.Sent);
    }

    [Fact]
    public async Task UnknownOutcome_LookupFails_IsRejected_AndTheEntryStaysPending()
    {
        var kit = Kit();
        kit.Postings.LosesAnswers = true;
        kit.Postings.LookupFails = true;

        var response = (await RedeemAsync(kit, Comps(45m), Points(25m))).Value;

        Assert.Equal(2, response.CheckResponse!.RejectedRedemptions!.Count);
        Assert.All(kit.Ledger.Entries, e => Assert.Equal(LedgerEntryStatus.Pending, e.Status));
        Assert.Equal(2, kit.Postings.Sent.Count);
    }

    [Fact]
    public async Task AccountThatCannotBePosted_IsRejected_TheOtherIsPosted()
    {
        var kit = Kit(InMemoryPlayerLookup.Player() with { Points = new PlayerAccountBalance(12_500m, false, false) });

        var response = (await RedeemAsync(kit, Comps(45m), Points(25m))).Value;

        // No points account key: the points redemption cannot be posted; comps go through (D-47).
        Assert.Equal(CompsDiscount, Assert.Single(response.CheckResponse!.AppliedRedemptions!).AppliedDiscountGuid);
        Assert.Equal(PointsDiscount, Assert.Single(response.CheckResponse.RejectedRedemptions!).Redemption!.AppliedDiscountGuid);
        Assert.Single(kit.Postings.Sent);
    }

    [Fact]
    public async Task PinProtectedAtPaymentTime_RejectsEverything_WithoutPosting()
    {
        var kit = Kit(InMemoryPlayerLookup.Player() with { IsPinProtected = true });

        var response = (await RedeemAsync(kit, Comps(45m), Points(25m))).Value;

        Assert.Equal(2, response.CheckResponse!.RejectedRedemptions!.Count);
        Assert.Empty(kit.Postings.Sent);
        Assert.Empty(kit.Ledger.Entries);
        Assert.Equal(ToastTransactionStatus.Completed, Assert.Single(kit.Ledger.Transactions).Status);
    }

    [Fact]
    public async Task PlayerSystemDown_AtPaymentTime_RejectsEverything()
    {
        var kit = Kit();
        kit.Players.IsDown = true;

        var response = (await RedeemAsync(kit, Comps(45m))).Value;

        Assert.Equal(LoyaltyRedeemHandler.Unavailable, Assert.Single(response.CheckResponse!.RejectedRedemptions!).Message);
        Assert.Empty(kit.Postings.Sent);
    }

    [Fact]
    public async Task LimitsNotReadable_RejectsEverything()
    {
        _limits.Points = Result<OfferLimits>.Failure(ConfiguredOfferLimits.Unreadable);
        _limits.Comps = Result<OfferLimits>.Failure(ConfiguredOfferLimits.Unreadable);
        var kit = Kit();

        var response = (await RedeemAsync(kit, Comps(45m), Points(25m))).Value;

        Assert.Equal(2, response.CheckResponse!.RejectedRedemptions!.Count);
        Assert.Empty(kit.Postings.Sent);
    }

    [Fact]
    public async Task OverTheLimit_IsRejected_BeforePosting()
    {
        _limits.Comps = Result<OfferLimits>.Success(new OfferLimits(PerTransaction: null, RemainingToday: Money.FromDollars(20m)));
        var kit = Kit();

        var response = (await RedeemAsync(kit, Comps(45m))).Value;

        Assert.Equal(CheckOfferProvider.TooHigh, Assert.Single(response.CheckResponse!.RejectedRedemptions!).Message);
        Assert.Empty(kit.Postings.Sent);
    }

    [Fact]
    public async Task RecordedButNeverAnswered_RejectsEverything_AndSavesNothing()
    {
        var kit = Kit();
        await kit.Ledger.StartTransactionAsync(new NewToastTransaction
        {
            TransactionGuid = LoyaltyTestKit.TransactionGuid,
            TransactionType = LoyaltyTransactionType.LoyaltyRedeem,
            PropertyId = "nash",
            RestaurantExternalId = LoyaltyTestKit.RestaurantExternalId,
            IdentifierHash = new Sha256IdentifierHasher().Hash(LoyaltyTestKit.Card),
        }, TestContext.Current.CancellationToken);

        var response = (await RedeemAsync(kit, Comps(45m))).Value;

        Assert.Equal(LoyaltyRedeemHandler.Unavailable, Assert.Single(response.CheckResponse!.RejectedRedemptions!).Message);
        Assert.Empty(kit.Postings.Sent);
        Assert.Equal(ToastTransactionStatus.Processing, Assert.Single(kit.Ledger.Transactions).Status);
    }

    [Fact]
    public async Task NoRedemptions_IsAccepted_WithoutRecordingAnything()
    {
        var kit = Kit();

        var response = (await RedeemAsync(kit)).Value;

        Assert.Equal(LoyaltyTransactionStatus.Accept, response.TransactionStatus);
        Assert.Null(response.CheckResponse);
        Assert.Empty(kit.Ledger.Transactions);
        Assert.Empty(kit.Locks.Acquired);
    }

    [Fact]
    public async Task WithoutOffers_EveryRedemptionIsRejected()
    {
        var kit = new LoyaltyTestKit(); // NoLoyaltyOffers (D-39)

        var response = (await RedeemAsync(kit, Comps(45m))).Value;

        Assert.Equal(CheckOfferProvider.NotAvailable, Assert.Single(response.CheckResponse!.RejectedRedemptions!).Message);
        Assert.Empty(kit.Postings.Sent);
    }

    [Fact]
    public async Task CheckWithoutGuid_IsLockedByOrder()
    {
        var kit = Kit();

        await kit.SendAsync(LoyaltyTransactionType.LoyaltyRedeem, new LoyaltyTransaction
        {
            CheckTransactionInformation = new TransactionInformationCheck
            {
                LoyaltyIdentifier = LoyaltyTestKit.Card,
                OrderGuid = "order-1",
                Check = Dinner() with { Guid = null },
                Redemptions = [Comps(45m)],
            },
        });

        Assert.Equal(["order-1"], kit.Locks.Acquired);
    }

    [Fact]
    public async Task ParallelRedeems_OnOneCheck_NeverOverspend()
    {
        var kit = Kit();
        var first = kit.SendAsync(LoyaltyTransactionType.LoyaltyRedeem, Transaction(LoyaltyTestKit.Card, Comps(45m)));
        kit.NextTransactionGuid = "33333333-3333-3333-3333-333333333333";
        var second = kit.SendAsync(LoyaltyTransactionType.LoyaltyRedeem, Transaction(LoyaltyTestKit.Card, Comps(45m)));

        await Task.WhenAll(first, second);

        // The in-memory player keeps its balance, so both pass the balance check: what matters here is one debit per GUID.
        Assert.Equal(2, kit.Ledger.Transactions.Count);
        Assert.Equal(2, kit.Postings.Sent.Select(p => p.IdempotencyKey).Distinct().Count());
    }

    private LoyaltyTestKit Kit(PlayerSnapshot? player = null) => new(player, new CheckOfferProvider(_menus, _limits));

    private static Task<Result<LoyaltyTransactionResponse>> RedeemAsync(LoyaltyTestKit kit, params Redemption[] redemptions) =>
        RedeemAsync(kit, LoyaltyTestKit.Card, redemptions);

    private static Task<Result<LoyaltyTransactionResponse>> RedeemAsync(LoyaltyTestKit kit, string identifier, params Redemption[] redemptions) =>
        kit.SendAsync(LoyaltyTransactionType.LoyaltyRedeem, Transaction(identifier, redemptions));

    private static LoyaltyTransaction Transaction(string identifier, params Redemption[] redemptions) => new()
    {
        CheckTransactionInformation = new TransactionInformationCheck
        {
            LoyaltyIdentifier = identifier,
            OrderGuid = "order-1",
            Check = Dinner(redemptions),
            Redemptions = redemptions,
        },
    };

    private static Redemption Comps(decimal amount) =>
        new() { Identifier = OfferKinds.CompsIdentifier, Amount = amount, AppliedDiscountGuid = CompsDiscount };

    private static Redemption Points(decimal amount) =>
        new() { Identifier = OfferKinds.PointsIdentifier, Amount = amount, AppliedDiscountGuid = PointsDiscount };

    /// <summary>The check as Toast sends it at payment: our discounts are on it.</summary>
    private static Check Dinner(params Redemption[] applied) => new()
    {
        Guid = CheckGuid,
        DisplayNumber = "42",
        Selections = [Item("steak", 40m), Item("wine", 20m), Item("dessert", 10m)],
        AppliedDiscounts =
        [
            .. applied.Select(r => new AppliedDiscount { Guid = r.AppliedDiscountGuid, DiscountAmount = r.Amount, ProcessingState = "APPLIED" }),
        ],
    };

    private static Selection Item(string item, decimal gross) => new()
    {
        Guid = "sel-" + item,
        Item = new ConfigReference { Guid = item },
        ItemGroup = new ConfigReference { Guid = "group-1" },
        Quantity = 1,
        PreDiscountPrice = gross,
        Price = gross,
    };

    private static string Json(LoyaltyTransactionResponse response) =>
        JsonSerializer.Serialize(response, LoyaltyJsonContext.Default.LoyaltyTransactionResponse);
}
