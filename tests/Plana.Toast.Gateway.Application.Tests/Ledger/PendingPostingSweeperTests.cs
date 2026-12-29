using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Ledger;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Application.Tests.Loyalty;
using Plana.Toast.Gateway.Application.Tests.Menus;
using Plana.Toast.Gateway.Tests.Shared;

namespace Plana.Toast.Gateway.Application.Tests.Ledger;

/// <summary>The PENDING sweeper (D-27, D-46). Entries are looked up once they are older than the grace period.</summary>
public sealed class PendingPostingSweeperTests
{
    private static readonly TimeSpan Grace = TimeSpan.FromMinutes(2);
    private static readonly PlayerRef Player = InMemoryPlayerLookup.Player().Player;

    private readonly LoyaltyTestKit _kit = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task PostedInThePlayerSystem_BecomesPosted_AndIsFlaggedForReview()
    {
        var entry = await PendingAsync();
        await _kit.Postings.DebitAsync(Request(entry), _kit.Property, Ct); // it did go through after the timeout

        var result = await SweepAsync();

        Assert.Equal([entry.Id], result.PostedLate);
        var swept = Assert.Single(_kit.Ledger.Entries);
        Assert.Equal(LedgerEntryStatus.Posted, swept.Status);
        Assert.Equal(PendingPostingSweeper.PostedLateReason, swept.StatusReason);
        Assert.NotNull(swept.ProviderTransactionId);
        Assert.True(swept.NeedsReview); // its discount is not on the check: the value goes back to the player (D-29)
        Assert.Equal(PendingPostingSweeper.Actor, Assert.Single(_kit.Ledger.Changes).ChangedBy);
        Assert.Single(_kit.Postings.Sent); // looked up, never sent again (D-46)
    }

    [Fact]
    public async Task NotPosted_BecomesFailed()
    {
        var entry = await PendingAsync();

        var result = await SweepAsync();

        Assert.Equal([entry.Id], result.NotPosted);
        var swept = Assert.Single(_kit.Ledger.Entries);
        Assert.Equal(LedgerEntryStatus.Failed, swept.Status);
        Assert.Equal(PendingPostingSweeper.NotPostedReason, swept.StatusReason);
        Assert.False(swept.NeedsReview);
    }

    [Fact]
    public async Task LookupFails_StaysPending_ForTheNextRun()
    {
        var entry = await PendingAsync();
        _kit.Postings.LookupFails = true;

        var result = await SweepAsync();

        Assert.Equal([entry.Id], result.StillUnknown);
        Assert.Equal(LedgerEntryStatus.Pending, Assert.Single(_kit.Ledger.Entries).Status);
    }

    [Fact]
    public async Task YoungEntry_IsNotTouched()
    {
        await PendingAsync();

        var result = await SweepAsync(now: DateTimeOffset.UtcNow);

        Assert.Equal(0, result.Total);
        Assert.Equal(LedgerEntryStatus.Pending, Assert.Single(_kit.Ledger.Entries).Status);
    }

    [Fact]
    public async Task EntryThatCannotBeLookedUp_StaysPending()
    {
        var noKey = await PendingAsync(key: null);
        var unknownProperty = await PendingAsync(propertyId: "gone");

        var result = await SweepAsync();

        Assert.Equal([noKey.Id, unknownProperty.Id], result.CannotLookUp);
        Assert.All(_kit.Ledger.Entries, e => Assert.Equal(LedgerEntryStatus.Pending, e.Status));
    }

    [Fact]
    public async Task OneRun_LooksAtMostTheBatchSize()
    {
        await PendingAsync();
        await PendingAsync();
        await PendingAsync();

        var result = await SweepAsync(maxCount: 2);

        Assert.Equal(2, result.Total);
        Assert.Single(_kit.Ledger.Entries, e => e.Status == LedgerEntryStatus.Pending);
    }

    private Task<SweepResult> SweepAsync(DateTimeOffset? now = null, int maxCount = 50) =>
        new PendingPostingSweeper(_kit.Ledger, new OneRestaurant(_kit.Property), _kit, new FixedClock(now ?? DateTimeOffset.UtcNow.AddMinutes(10)))
            .SweepAsync(Grace, maxCount, Ct);

    private async Task<LedgerEntry> PendingAsync(string? key = "generate", string propertyId = "nash")
    {
        var added = await _kit.Ledger.AddEntryAsync(new NewLedgerEntry
        {
            ToastTransactionId = 1,
            PropertyId = propertyId,
            EntryType = LedgerEntryType.Debit,
            ValueKind = LedgerValueKind.Comps,
            Origin = LedgerEntryOrigin.Toast,
            Status = LedgerEntryStatus.Pending,
            Player = Player,
            ProviderAccountId = "17",
            IdempotencyKey = key is null ? null : PostingIds.NewDebit(),
            Amount = Money.FromDollars(45m),
            CreatedBy = "API",
        }, Ct);
        return added.Value;
    }

    private static PostingRequest Request(LedgerEntry entry) => new()
    {
        Player = entry.Player,
        AccountKey = entry.ProviderAccountId!,
        IdempotencyKey = entry.IdempotencyKey!,
        Amount = PostingAmount.Of(entry.Amount),
        Comment = "Toast check 42",
    };

    private sealed class OneRestaurant(PropertySettings property) : IPropertySettingsProvider
    {
        public ValueTask<PropertySettings?> FindByRestaurantAsync(string restaurantExternalId, CancellationToken cancellationToken) =>
            ValueTask.FromResult<PropertySettings?>(property);

        public ValueTask<IReadOnlyList<RestaurantSettings>> ListRestaurantsAsync(CancellationToken cancellationToken) =>
            ValueTask.FromResult<IReadOnlyList<RestaurantSettings>>([new(LoyaltyTestKit.RestaurantExternalId, property)]);
    }
}
