using System.Security.Cryptography;
using System.Text;

using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Ledger;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Tests.Ledger;

public sealed class ToastReplayGuardTests
{
    private const string Card = "6001234567";
    private const string TokenOfSamePlayer = "token-of-player-601";
    private static readonly PlayerRef Player601 = new("NCONNECT", "900000601");
    private static readonly PlayerRef Player602 = new("NCONNECT", "900000602");

    private readonly FakeStore _store = new();
    private readonly ToastReplayGuard _guard;
    private int _resolveCalls;

    public ToastReplayGuardTests() => _guard = new ToastReplayGuard(_store, new Sha256Hasher());

    [Fact]
    public async Task NewRequest_IsRecordedWithHashAndPlayer_AndProcessed()
    {
        var result = await CheckAsync(Card, Player601);

        Assert.Equal(ReplayOutcome.Process, result.Value.Outcome);
        Assert.Equal(1, _resolveCalls);
        var saved = Assert.Single(_store.Transactions);
        Assert.Equal(Player601, saved.Player);
        Assert.NotNull(saved.IdentifierHash);
        Assert.DoesNotContain(Card, Encoding.UTF8.GetString(saved.IdentifierHash.Value.Span), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExactRepeat_AfterCompletion_IsReplayed_WithoutCallingThePlayerSystem()
    {
        var first = await CheckAsync(Card, Player601);
        _store.Complete(first.Value.Transaction.Id);
        _resolveCalls = 0;

        var repeat = await CheckAsync(Card, Player601);

        Assert.Equal(ReplayOutcome.Replay, repeat.Value.Outcome);
        Assert.Equal(first.Value.Transaction.Id, repeat.Value.Transaction.Id);
        Assert.Equal(0, _resolveCalls);
        Assert.Single(_store.Transactions);
    }

    [Fact]
    public async Task Repeat_WhileTheFirstIsStillRunning_IsInProgress()
    {
        await CheckAsync(Card, Player601);

        var repeat = await CheckAsync(Card, Player601);

        Assert.Equal(ReplayOutcome.InProgress, repeat.Value.Outcome);
    }

    [Fact]
    public async Task Repeat_WithAnotherIdentifierOfTheSamePlayer_IsTheSamePlayer()
    {
        var first = await CheckAsync(Card, Player601);
        _store.Complete(first.Value.Transaction.Id);
        _resolveCalls = 0;

        var repeat = await CheckAsync(TokenOfSamePlayer, Player601);

        Assert.Equal(ReplayOutcome.Replay, repeat.Value.Outcome);
        Assert.Equal(1, _resolveCalls);
    }

    [Fact]
    public async Task Repeat_ForAnotherPlayer_IsRefused()
    {
        var first = await CheckAsync(Card, Player601);
        _store.Complete(first.Value.Transaction.Id);

        var repeat = await CheckAsync("6009999999", Player602);

        Assert.Equal(LedgerErrors.PlayerMismatch, repeat.Error);
        Assert.Single(_store.Transactions);
    }

    [Fact]
    public async Task Repeat_WhosePlayerIsNotFound_IsRefused()
    {
        await CheckAsync(Card, Player601);

        var repeat = await CheckAsync("6009999999", player: null);

        Assert.Equal(LedgerErrors.PlayerMismatch, repeat.Error);
    }

    [Fact]
    public async Task Repeat_AddingOrDroppingTheIdentifier_IsRefused()
    {
        await CheckAsync(identifier: null, player: null, guid: "no-identifier");
        await CheckAsync(Card, Player601, guid: "with-identifier");

        Assert.Equal(LedgerErrors.PlayerMismatch, (await CheckAsync(Card, Player601, guid: "no-identifier")).Error);
        Assert.Equal(LedgerErrors.PlayerMismatch, (await CheckAsync(null, null, guid: "with-identifier")).Error);
    }

    [Fact]
    public async Task Repeat_WithoutIdentifier_BothTimes_IsTheSame()
    {
        await CheckAsync(identifier: null, player: null);

        var repeat = await CheckAsync(identifier: null, player: null);

        Assert.Equal(ReplayOutcome.InProgress, repeat.Value.Outcome);
        Assert.Equal(0, _resolveCalls);
    }

    [Fact]
    public async Task SameGuid_OtherType_IsAnotherRequest()
    {
        await CheckAsync(Card, Player601, type: LoyaltyTransactionType.LoyaltyRedeem);

        var other = await CheckAsync(Card, Player601, type: LoyaltyTransactionType.LoyaltyAccrue);

        Assert.Equal(ReplayOutcome.Process, other.Value.Outcome);
        Assert.Equal(2, _store.Transactions.Count);
    }

    [Fact]
    public async Task ParallelRequest_RecordedFirst_IsUsed()
    {
        _store.RecordInParallel = Player601;

        var result = await CheckAsync(Card, Player601);

        Assert.Equal(ReplayOutcome.InProgress, result.Value.Outcome);
        Assert.Equal(1, _resolveCalls);
    }

    private Task<Result<ReplayDecision>> CheckAsync(
        string? identifier,
        PlayerRef? player,
        string guid = "6c3f1e0a-0000-4000-8000-000000000001",
        LoyaltyTransactionType type = LoyaltyTransactionType.LoyaltyRedeem)
    {
        var request = new ToastReplayRequest
        {
            TransactionGuid = guid,
            TransactionType = type,
            PropertyId = "nash",
            RestaurantExternalId = "nash-restaurant-1",
            Identifier = identifier,
        };
        return _guard.CheckAsync(
            request,
            _ =>
            {
                _resolveCalls++;
                return Task.FromResult(player);
            },
            TestContext.Current.CancellationToken);
    }

    private sealed class Sha256Hasher : IIdentifierHasher
    {
        public IdentifierHash Hash(string identifier) => new("t", SHA256.HashData(Encoding.UTF8.GetBytes(identifier)));

        public bool Matches(string identifier, IdentifierHash stored) => Hash(identifier).Value.Span.SequenceEqual(stored.Value.Span);
    }

    /// <summary>Only the transaction part of the ledger, as the guard uses it.</summary>
    private sealed class FakeStore : ILedgerStore
    {
        public List<ToastTransactionRecord> Transactions { get; } = [];

        /// <summary>When set, the next insert finds a row another request just recorded for this player.</summary>
        public PlayerRef? RecordInParallel { get; set; }

        public void Complete(long id)
        {
            var i = Transactions.FindIndex(t => t.Id == id);
            Transactions[i] = Transactions[i] with { Status = ToastTransactionStatus.Completed, ResponseHttpStatus = 200 };
        }

        public Task<ToastTransactionRecord?> FindTransactionAsync(
            string transactionGuid, LoyaltyTransactionType transactionType, CancellationToken cancellationToken) =>
            Task.FromResult(Transactions.SingleOrDefault(t => t.TransactionGuid == transactionGuid && t.TransactionType == transactionType));

        public Task<ToastTransactionStart> StartTransactionAsync(NewToastTransaction transaction, CancellationToken cancellationToken)
        {
            if (RecordInParallel is { } player)
            {
                RecordInParallel = null;
                var parallel = Add(transaction with { Player = player });
                return Task.FromResult(new ToastTransactionStart(false, parallel));
            }

            return Task.FromResult(new ToastTransactionStart(true, Add(transaction)));
        }

        public Task CompleteTransactionAsync(long transactionId, int httpStatus, string? body, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Result<LedgerEntry>> AddEntryAsync(NewLedgerEntry entry, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Result<LedgerEntry>> ChangeStatusAsync(LedgerStatusChange change, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<LedgerEntry?> FindEntryAsync(long entryId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<LedgerEntry>> ListPendingAsync(DateTimeOffset createdBefore, int maxCount, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        private ToastTransactionRecord Add(NewToastTransaction transaction)
        {
            var record = new ToastTransactionRecord
            {
                Id = Transactions.Count + 1,
                TransactionGuid = transaction.TransactionGuid,
                TransactionType = transaction.TransactionType,
                IdentifierHash = transaction.IdentifierHash,
                Player = transaction.Player,
                Status = ToastTransactionStatus.Processing,
            };
            Transactions.Add(record);
            return record;
        }
    }
}
