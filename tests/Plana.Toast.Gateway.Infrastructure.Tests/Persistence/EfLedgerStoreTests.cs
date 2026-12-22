using Microsoft.EntityFrameworkCore;

using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Ledger;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;
using Plana.Toast.Gateway.Infrastructure.Persistence;

namespace Plana.Toast.Gateway.Infrastructure.Tests.Persistence;

/// <summary>Against a real PostgreSQL database: the safety rules live in its constraints. Skipped without one.</summary>
public sealed class EfLedgerStoreTests(LedgerDatabase database) : IClassFixture<LedgerDatabase>
{
    private static readonly PlayerRef Player = new("NCONNECT", "900000601");
    private static readonly IdentifierHash Hash = new("1", new byte[] { 1, 2, 3 });

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Transaction_IsRecordedOnce_PerGuidAndType()
    {
        var guid = Guid.NewGuid().ToString();
        var first = await NewStore().StartTransactionAsync(NewTransaction(guid), Ct);

        var again = await NewStore().StartTransactionAsync(NewTransaction(guid) with { Player = new PlayerRef("NCONNECT", "other") }, Ct);
        var otherType = await NewStore().StartTransactionAsync(NewTransaction(guid) with { TransactionType = LoyaltyTransactionType.LoyaltyAccrue }, Ct);

        Assert.True(first.Created);
        Assert.False(again.Created);
        Assert.Equal(first.Transaction, again.Transaction); // the first one, unchanged
        Assert.Equal(Player, again.Transaction.Player);
        Assert.Equal(Hash.KeyId, again.Transaction.IdentifierHash!.KeyId);
        Assert.True(otherType.Created);
    }

    [Fact]
    public async Task ParallelStarts_RecordOneRow()
    {
        var guid = Guid.NewGuid().ToString();

        var starts = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => NewStore().StartTransactionAsync(NewTransaction(guid), Ct)));

        Assert.Single(starts, s => s.Created);
        Assert.Single(starts.Select(s => s.Transaction.Id).Distinct());
    }

    [Fact]
    public async Task CompletedTransaction_KeepsTheResponse()
    {
        var store = NewStore();
        var guid = Guid.NewGuid().ToString();
        var start = await store.StartTransactionAsync(NewTransaction(guid), Ct);

        await store.CompleteTransactionAsync(start.Transaction.Id, 200, """{"ok":true}""", Ct);

        var saved = await NewStore().FindTransactionAsync(guid, LoyaltyTransactionType.LoyaltyRedeem, Ct);
        Assert.Equal(ToastTransactionStatus.Completed, saved!.Status);
        Assert.Equal(200, saved.ResponseHttpStatus);
        Assert.Equal("""{"ok":true}""", saved.ResponseBody);
    }

    [Fact]
    public async Task NewEntry_IsSavedWithItsFirstHistoryRow()
    {
        var debit = (await NewStore().AddEntryAsync(Debit(), Ct)).Value;

        Assert.Equal(LedgerEntryStatus.Pending, debit.Status);
        Assert.Equal(Player, debit.Player);
        Assert.Equal(Money.FromDollars(25m), debit.Amount);
        var history = await HistoryAsync(debit.Id);
        Assert.Equal([(null, "PENDING")], history);
    }

    [Fact]
    public async Task EntryCannotStartPosted() =>
        Assert.Equal(LedgerErrors.InvalidStatusChange, (await NewStore().AddEntryAsync(Debit() with { Status = LedgerEntryStatus.Posted }, Ct)).Error);

    [Fact]
    public async Task SamePostingKey_IsRefused()
    {
        var entry = Debit();
        await NewStore().AddEntryAsync(entry, Ct);

        var again = await NewStore().AddEntryAsync(entry, Ct);

        Assert.Equal(LedgerErrors.DuplicatePostingId, again.Error);
    }

    [Fact]
    public async Task SecondCredit_ForTheSameDebit_IsRefused_EvenWithAnotherKey()
    {
        var debit = (await NewStore().AddEntryAsync(Debit(), Ct)).Value;
        await NewStore().AddEntryAsync(CreditFor(debit), Ct);

        var sameKey = await NewStore().AddEntryAsync(CreditFor(debit), Ct);
        var otherKey = await NewStore().AddEntryAsync(CreditFor(debit) with { IdempotencyKey = "C" + PostingIds.NewDebit()[1..] }, Ct);

        // The same key breaks both rules; PostgreSQL reports whichever index it checks first.
        Assert.Contains(sameKey.Error, new[] { LedgerErrors.DuplicatePostingId, LedgerErrors.AlreadyCredited });
        Assert.Equal(LedgerErrors.AlreadyCredited, otherKey.Error);
    }

    [Fact]
    public async Task FailedCredit_IsRetriedWithTheSameKey_ButOnlyOnce()
    {
        var debit = (await NewStore().AddEntryAsync(Debit(), Ct)).Value;
        var credit = (await NewStore().AddEntryAsync(CreditFor(debit), Ct)).Value;
        await NewStore().ChangeStatusAsync(Change(credit.Id, LedgerEntryStatus.Pending, LedgerEntryStatus.Failed), Ct);

        // Same OASIS ID: if the first credit was posted after all, OASIS answers "duplicate" instead of posting it again.
        var retry = await NewStore().AddEntryAsync(CreditFor(debit), Ct);
        var secondRetry = await NewStore().AddEntryAsync(CreditFor(debit), Ct);

        Assert.True(retry.IsSuccess);
        Assert.Equal(credit.IdempotencyKey, retry.Value.IdempotencyKey);
        Assert.True(secondRetry.IsFailure); // the first retry is not FAILED, so the key and the debit are taken
    }

    [Fact]
    public async Task FailedDebitKey_DoesNotBlockItsUseByAnEntryThatIsNotFailed()
    {
        var debit = (await NewStore().AddEntryAsync(Debit(), Ct)).Value;
        await NewStore().ChangeStatusAsync(Change(debit.Id, LedgerEntryStatus.Pending, LedgerEntryStatus.Failed), Ct);

        var again = await NewStore().AddEntryAsync(Debit() with { IdempotencyKey = debit.IdempotencyKey }, Ct);

        Assert.True(again.IsSuccess);
    }

    [Fact]
    public async Task StatusChange_IsSaved_WithHistory()
    {
        var debit = (await NewStore().AddEntryAsync(Debit(), Ct)).Value;

        var posted = await NewStore().ChangeStatusAsync(
            Change(debit.Id, LedgerEntryStatus.Pending, LedgerEntryStatus.Posted) with { ProviderTransactionId = "12345", NeedsReview = true }, Ct);

        Assert.Equal(LedgerEntryStatus.Posted, posted.Value.Status);
        Assert.Equal("12345", posted.Value.ProviderTransactionId);
        Assert.True(posted.Value.NeedsReview);
        Assert.Equal([(null, "PENDING"), ("PENDING", "POSTED")], await HistoryAsync(debit.Id));
    }

    [Fact]
    public async Task StatusChange_FromAStatusTheEntryNoLongerHas_IsAConflict()
    {
        var debit = (await NewStore().AddEntryAsync(Debit(), Ct)).Value;
        await NewStore().ChangeStatusAsync(Change(debit.Id, LedgerEntryStatus.Pending, LedgerEntryStatus.Posted), Ct);

        var late = await NewStore().ChangeStatusAsync(Change(debit.Id, LedgerEntryStatus.Pending, LedgerEntryStatus.Failed), Ct);

        Assert.Equal(LedgerErrors.StatusConflict, late.Error);
        Assert.Equal(LedgerEntryStatus.Posted, (await NewStore().FindEntryAsync(debit.Id, Ct))!.Status);
        Assert.Equal(2, (await HistoryAsync(debit.Id)).Count);
    }

    [Fact]
    public async Task ParallelStatusChanges_OnlyOneWins()
    {
        var debit = (await NewStore().AddEntryAsync(Debit(), Ct)).Value;

        var results = await Task.WhenAll(
            Enumerable.Range(0, 8).Select(i => NewStore().ChangeStatusAsync(
                Change(debit.Id, LedgerEntryStatus.Pending, i % 2 == 0 ? LedgerEntryStatus.Posted : LedgerEntryStatus.Failed), Ct)));

        Assert.Single(results, r => r.IsSuccess);
        Assert.All(results.Where(r => r.IsFailure), r => Assert.Equal(LedgerErrors.StatusConflict, r.Error));
        Assert.Equal(2, (await HistoryAsync(debit.Id)).Count);
    }

    [Theory]
    [InlineData(LedgerEntryType.Debit, LedgerEntryStatus.Pending, LedgerEntryStatus.Reversed)]
    [InlineData(LedgerEntryType.Credit, LedgerEntryStatus.Posted, LedgerEntryStatus.Reversed)]
    public async Task ChangeNotInTheRules_IsRefused(LedgerEntryType type, LedgerEntryStatus from, LedgerEntryStatus to)
    {
        var debit = (await NewStore().AddEntryAsync(Debit(), Ct)).Value;
        var entry = type == LedgerEntryType.Debit ? debit : (await NewStore().AddEntryAsync(CreditFor(debit), Ct)).Value;
        if (from == LedgerEntryStatus.Posted)
        {
            await NewStore().ChangeStatusAsync(Change(entry.Id, LedgerEntryStatus.Pending, LedgerEntryStatus.Posted), Ct);
        }

        Assert.Equal(LedgerErrors.InvalidStatusChange, (await NewStore().ChangeStatusAsync(Change(entry.Id, from, to), Ct)).Error);
    }

    [Fact]
    public async Task UnknownEntry_IsNotFound() =>
        Assert.Equal(LedgerErrors.NotFound,
            (await NewStore().ChangeStatusAsync(Change(long.MaxValue, LedgerEntryStatus.Pending, LedgerEntryStatus.Posted), Ct)).Error);

    [Fact]
    public async Task PendingList_HasOnlyOldPendingEntries_OldestFirst()
    {
        var clock = new SettableClock(new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero).AddMinutes(Random.Shared.Next(1_000_000)));
        var older = (await NewStore(clock).AddEntryAsync(Debit(), Ct)).Value;
        clock.Now += TimeSpan.FromSeconds(1);
        var old = (await NewStore(clock).AddEntryAsync(Debit(), Ct)).Value;
        var posted = (await NewStore(clock).AddEntryAsync(Debit(), Ct)).Value;
        await NewStore(clock).ChangeStatusAsync(Change(posted.Id, LedgerEntryStatus.Pending, LedgerEntryStatus.Posted), Ct);
        clock.Now += TimeSpan.FromMinutes(5);
        var recent = (await NewStore(clock).AddEntryAsync(Debit(), Ct)).Value;

        var pending = await NewStore().ListPendingAsync(clock.Now.AddMinutes(-1), 1000, Ct);
        var ids = pending.Select(e => e.Id).ToList();

        Assert.True(ids.IndexOf(older.Id) >= 0 && ids.IndexOf(older.Id) < ids.IndexOf(old.Id));
        Assert.DoesNotContain(posted.Id, ids);
        Assert.DoesNotContain(recent.Id, ids);
    }

    [Fact]
    public async Task PointsEntry_WithoutRate_IsRefusedByTheDatabase() =>
        await Assert.ThrowsAsync<DbUpdateException>(() =>
            NewStore().AddEntryAsync(Debit() with { ValueKind = LedgerValueKind.Points, Points = 2500 }, Ct));

    private EfLedgerStore NewStore(TimeProvider? clock = null) => new(database.CreateContext(), clock ?? TimeProvider.System);

    private async Task<List<(string?, string)>> HistoryAsync(long entryId)
    {
        await using var db = database.CreateContext();
        var rows = await db.LedgerEntryHistory.Where(h => h.LedgerEntryId == entryId).OrderBy(h => h.Id).ToListAsync(Ct);
        return [.. rows.Select(h => (h.OldStatus, h.NewStatus))];
    }

    private static NewToastTransaction NewTransaction(string guid) => new()
    {
        TransactionGuid = guid,
        TransactionType = LoyaltyTransactionType.LoyaltyRedeem,
        PropertyId = "nash",
        RestaurantExternalId = "nash-restaurant-1",
        IdentifierHash = Hash,
        Player = Player,
        CheckGuid = Guid.NewGuid().ToString(),
    };

    private static NewLedgerEntry Debit() => new()
    {
        PropertyId = "nash",
        EntryType = LedgerEntryType.Debit,
        ValueKind = LedgerValueKind.Comps,
        Origin = LedgerEntryOrigin.Toast,
        Status = LedgerEntryStatus.Pending,
        Player = Player,
        IdempotencyKey = PostingIds.NewDebit(),
        Amount = Money.FromDollars(25m),
        CreatedBy = "API",
    };

    private static NewLedgerEntry CreditFor(LedgerEntry debit) => Debit() with
    {
        EntryType = LedgerEntryType.Credit,
        OriginalEntryId = debit.Id,
        IdempotencyKey = PostingIds.CreditFor(debit.IdempotencyKey!),
    };

    private static LedgerStatusChange Change(long id, LedgerEntryStatus from, LedgerEntryStatus to) =>
        new() { EntryId = id, ExpectedStatus = from, NewStatus = to, ChangedBy = "API" };

    private sealed class SettableClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
