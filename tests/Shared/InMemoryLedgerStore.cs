using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Ledger;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Tests.Shared;

/// <summary>
/// In-memory ledger with the same rules as the PostgreSQL one: one Toast request per GUID and type, unique posting keys,
/// allowed status changes only from the expected status. Linked into the test projects that need it.
/// </summary>
internal sealed class InMemoryLedgerStore : ILedgerStore
{
    private readonly object _gate = new();
    private readonly List<ToastTransactionRecord> _transactions = [];
    private readonly List<(LedgerEntry Entry, NewLedgerEntry Added)> _entries = [];

    /// <summary>Recorded Toast requests.</summary>
    public IReadOnlyList<ToastTransactionRecord> Transactions
    {
        get
        {
            lock (_gate)
            {
                return [.. _transactions];
            }
        }
    }

    /// <summary>Entries as they are now.</summary>
    public IReadOnlyList<LedgerEntry> Entries
    {
        get
        {
            lock (_gate)
            {
                return [.. _entries.Select(e => e.Entry)];
            }
        }
    }

    /// <summary>Entries as they were added, with the fields <see cref="LedgerEntry"/> does not carry.</summary>
    public IReadOnlyList<NewLedgerEntry> Added
    {
        get
        {
            lock (_gate)
            {
                return [.. _entries.Select(e => e.Added)];
            }
        }
    }

    /// <summary>Every status change, in order.</summary>
    public List<LedgerStatusChange> Changes { get; } = [];

    public Task<ToastTransactionRecord?> FindTransactionAsync(
        string transactionGuid, LoyaltyTransactionType transactionType, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            return Task.FromResult(_transactions.SingleOrDefault(t => t.TransactionGuid == transactionGuid && t.TransactionType == transactionType));
        }
    }

    public Task<ToastTransactionStart> StartTransactionAsync(NewToastTransaction transaction, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        lock (_gate)
        {
            var earlier = _transactions.SingleOrDefault(t =>
                t.TransactionGuid == transaction.TransactionGuid && t.TransactionType == transaction.TransactionType);
            if (earlier is not null)
            {
                return Task.FromResult(new ToastTransactionStart(false, earlier));
            }

            var record = new ToastTransactionRecord
            {
                Id = _transactions.Count + 1,
                TransactionGuid = transaction.TransactionGuid,
                TransactionType = transaction.TransactionType,
                IdentifierHash = transaction.IdentifierHash,
                Player = transaction.Player,
                Status = ToastTransactionStatus.Processing,
            };
            _transactions.Add(record);
            return Task.FromResult(new ToastTransactionStart(true, record));
        }
    }

    public Task CompleteTransactionAsync(long transactionId, int httpStatus, string? body, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            var i = _transactions.FindIndex(t => t.Id == transactionId);
            if (i < 0)
            {
                throw new InvalidOperationException($"Toast transaction {transactionId} does not exist.");
            }

            _transactions[i] = _transactions[i] with
            {
                Status = ToastTransactionStatus.Completed,
                ResponseHttpStatus = httpStatus,
                ResponseBody = body,
            };
            return Task.CompletedTask;
        }
    }

    public Task<Result<LedgerEntry>> AddEntryAsync(NewLedgerEntry entry, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entry);
        cancellationToken.ThrowIfCancellationRequested();
        lock (_gate)
        {
            if (!LedgerStatusRules.IsValidInitial(entry.Status))
            {
                return Task.FromResult(Result<LedgerEntry>.Failure(LedgerErrors.InvalidStatusChange));
            }

            if (entry.IdempotencyKey is not null && _entries.Any(e => e.Entry.IdempotencyKey == entry.IdempotencyKey))
            {
                return Task.FromResult(Result<LedgerEntry>.Failure(LedgerErrors.DuplicatePostingId));
            }

            var saved = new LedgerEntry
            {
                Id = _entries.Count + 1,
                ToastTransactionId = entry.ToastTransactionId,
                PropertyId = entry.PropertyId,
                EntryType = entry.EntryType,
                ValueKind = entry.ValueKind,
                Origin = entry.Origin,
                Status = entry.Status,
                StatusReason = entry.StatusReason,
                Player = entry.Player,
                ProviderAccountId = entry.ProviderAccountId,
                IdempotencyKey = entry.IdempotencyKey,
                OriginalEntryId = entry.OriginalEntryId,
                Amount = entry.Amount,
                Points = entry.Points,
                NeedsReview = false,
                CreatedAt = DateTimeOffset.UtcNow,
            };
            _entries.Add((saved, entry));
            return Task.FromResult(Result<LedgerEntry>.Success(saved));
        }
    }

    public Task<Result<LedgerEntry>> ChangeStatusAsync(LedgerStatusChange change, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(change);
        lock (_gate)
        {
            var i = _entries.FindIndex(e => e.Entry.Id == change.EntryId);
            if (i < 0)
            {
                return Task.FromResult(Result<LedgerEntry>.Failure(LedgerErrors.NotFound));
            }

            var current = _entries[i].Entry;
            if (!LedgerStatusRules.CanChange(current.EntryType, change.ExpectedStatus, change.NewStatus))
            {
                return Task.FromResult(Result<LedgerEntry>.Failure(LedgerErrors.InvalidStatusChange));
            }

            if (current.Status != change.ExpectedStatus)
            {
                return Task.FromResult(Result<LedgerEntry>.Failure(LedgerErrors.StatusConflict));
            }

            var changed = current with
            {
                Status = change.NewStatus,
                StatusReason = change.Reason,
                ProviderTransactionId = change.ProviderTransactionId ?? current.ProviderTransactionId,
                NeedsReview = current.NeedsReview || change.NeedsReview,
            };
            _entries[i] = (changed, _entries[i].Added);
            Changes.Add(change);
            return Task.FromResult(Result<LedgerEntry>.Success(changed));
        }
    }

    public Task<LedgerEntry?> FindEntryAsync(long entryId, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            return Task.FromResult(_entries.Select(e => e.Entry).SingleOrDefault(e => e.Id == entryId));
        }
    }

    public Task<IReadOnlyList<LedgerEntry>> ListPendingAsync(DateTimeOffset createdBefore, int maxCount, CancellationToken cancellationToken)
    {
        lock (_gate)
        {
            IReadOnlyList<LedgerEntry> pending =
            [
                .. _entries.Select(e => e.Entry)
                    .Where(e => e.Status == LedgerEntryStatus.Pending && e.CreatedAt < createdBefore)
                    .OrderBy(e => e.CreatedAt).ThenBy(e => e.Id)
                    .Take(maxCount),
            ];
            return Task.FromResult(pending);
        }
    }
}
