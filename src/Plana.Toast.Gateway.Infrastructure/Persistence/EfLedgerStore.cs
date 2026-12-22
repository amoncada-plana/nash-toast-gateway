using Microsoft.EntityFrameworkCore;

using Npgsql;

using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Ledger;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Contracts.Toast;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Infrastructure.Persistence;

/// <summary>The ledger in PostgreSQL. Uniqueness is enforced by the database, so it also holds across processes.</summary>
internal sealed class EfLedgerStore(GatewayDbContext db, TimeProvider timeProvider) : ILedgerStore
{
    public async Task<ToastTransactionRecord?> FindTransactionAsync(
        string transactionGuid, LoyaltyTransactionType transactionType, CancellationToken cancellationToken)
    {
        var type = ToastWireNames.ToWireName(transactionType);
        var row = await db.ToastTransactions.AsNoTracking()
            .SingleOrDefaultAsync(r => r.ToastTransactionGuid == transactionGuid && r.TransactionType == type, cancellationToken)
            .ConfigureAwait(false);
        return row is null ? null : ToRecord(row);
    }

    public async Task<ToastTransactionStart> StartTransactionAsync(NewToastTransaction transaction, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        var row = new ToastTransactionRow
        {
            ToastTransactionGuid = transaction.TransactionGuid,
            TransactionType = ToastWireNames.ToWireName(transaction.TransactionType),
            PropertyId = transaction.PropertyId,
            RestaurantExternalId = transaction.RestaurantExternalId,
            IdentifierHash = transaction.IdentifierHash?.Value.ToArray(),
            IdentifierHashKeyId = transaction.IdentifierHash?.KeyId,
            ProviderKey = transaction.Player?.PlayerSystem,
            ProviderPlayerId = transaction.Player?.PlayerKey,
            OrderGuid = transaction.OrderGuid,
            CheckGuid = transaction.CheckGuid,
            CheckNumber = transaction.CheckNumber,
            ReversedTransactionGuid = transaction.ReversedTransactionGuid,
            Status = LedgerNames.Text(ToastTransactionStatus.Processing),
            ReceivedAt = timeProvider.GetUtcNow(),
        };

        db.ToastTransactions.Add(row);
        try
        {
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return new ToastTransactionStart(true, ToRecord(row));
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex, LedgerNames.ToastTransactionKey))
        {
            // Recorded at the same moment by a parallel request: return that one.
            db.ChangeTracker.Clear();
            var earlier = await FindTransactionAsync(transaction.TransactionGuid, transaction.TransactionType, cancellationToken)
                .ConfigureAwait(false);
            return new ToastTransactionStart(false, earlier ?? throw new InvalidOperationException("The recorded transaction disappeared."));
        }
        finally
        {
            db.ChangeTracker.Clear();
        }
    }

    public async Task CompleteTransactionAsync(long transactionId, int httpStatus, string? body, CancellationToken cancellationToken)
    {
        var completed = LedgerNames.Text(ToastTransactionStatus.Completed);
        var status = checked((short)httpStatus);
        var now = timeProvider.GetUtcNow();
        var updated = await db.ToastTransactions.Where(r => r.Id == transactionId)
            .ExecuteUpdateAsync(
                s => s.SetProperty(r => r.Status, completed)
                    .SetProperty(r => r.ResponseHttpStatus, status)
                    .SetProperty(r => r.ResponseBody, body)
                    .SetProperty(r => r.CompletedAt, now),
                cancellationToken)
            .ConfigureAwait(false);
        if (updated == 0)
        {
            throw new InvalidOperationException($"Toast transaction {transactionId} does not exist.");
        }
    }

    public async Task<Result<LedgerEntry>> AddEntryAsync(NewLedgerEntry entry, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (!LedgerStatusRules.IsValidInitial(entry.Status))
        {
            return Result<LedgerEntry>.Failure(LedgerErrors.InvalidStatusChange);
        }

        var now = timeProvider.GetUtcNow();
        var row = ToRow(entry, now);
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            db.LedgerEntries.Add(row);
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            db.LedgerEntryHistory.Add(History(row.Id, null, row.Status, entry.StatusReason, entry.CreatedBy, now));
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex, LedgerNames.IdempotencyKeyIndex))
        {
            return Result<LedgerEntry>.Failure(LedgerErrors.DuplicatePostingId);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex, LedgerNames.OneCreditPerDebitIndex))
        {
            return Result<LedgerEntry>.Failure(LedgerErrors.AlreadyCredited);
        }
        finally
        {
            db.ChangeTracker.Clear();
        }

        return Result<LedgerEntry>.Success(ToEntry(row));
    }

    public async Task<Result<LedgerEntry>> ChangeStatusAsync(LedgerStatusChange change, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(change);

        var entryType = await db.LedgerEntries.AsNoTracking().Where(r => r.Id == change.EntryId).Select(r => r.EntryType)
            .SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        if (entryType is null)
        {
            return Result<LedgerEntry>.Failure(LedgerErrors.NotFound);
        }

        if (!LedgerStatusRules.CanChange(LedgerNames.Parse<LedgerEntryType>(entryType), change.ExpectedStatus, change.NewStatus))
        {
            return Result<LedgerEntry>.Failure(LedgerErrors.InvalidStatusChange);
        }

        var expected = LedgerNames.Text(change.ExpectedStatus);
        var status = LedgerNames.Text(change.NewStatus);
        var now = timeProvider.GetUtcNow();
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            // Applied only if nobody changed the status since the caller read it: two processes cannot both move one entry.
            var rows = await db.LedgerEntries.Where(r => r.Id == change.EntryId && r.Status == expected)
                .ExecuteUpdateAsync(
                    s =>
                    {
                        s.SetProperty(r => r.Status, status)
                            .SetProperty(r => r.StatusReason, change.Reason)
                            .SetProperty(r => r.UpdatedAt, now);
                        if (change.NewStatus == LedgerEntryStatus.Posted)
                        {
                            s.SetProperty(r => r.PostedAt, now);
                        }

                        if (change.ProviderTransactionId is not null)
                        {
                            s.SetProperty(r => r.ProviderTransactionId, change.ProviderTransactionId);
                        }

                        if (change.NeedsReview)
                        {
                            s.SetProperty(r => r.NeedsReview, true);
                        }
                    },
                    cancellationToken)
                .ConfigureAwait(false);
            if (rows == 0)
            {
                return Result<LedgerEntry>.Failure(LedgerErrors.StatusConflict);
            }

            db.LedgerEntryHistory.Add(History(change.EntryId, expected, status, change.Reason, change.ChangedBy, now));
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            await tx.CommitAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            db.ChangeTracker.Clear();
        }

        var entry = await FindEntryAsync(change.EntryId, cancellationToken).ConfigureAwait(false);
        return Result<LedgerEntry>.Success(entry ?? throw new InvalidOperationException("The changed entry disappeared."));
    }

    public async Task<LedgerEntry?> FindEntryAsync(long entryId, CancellationToken cancellationToken)
    {
        var row = await db.LedgerEntries.AsNoTracking().SingleOrDefaultAsync(r => r.Id == entryId, cancellationToken).ConfigureAwait(false);
        return row is null ? null : ToEntry(row);
    }

    public async Task<IReadOnlyList<LedgerEntry>> ListPendingAsync(DateTimeOffset createdBefore, int maxCount, CancellationToken cancellationToken)
    {
        var pending = LedgerNames.Pending;
        var rows = await db.LedgerEntries.AsNoTracking()
            .Where(r => r.Status == pending && r.CreatedAt < createdBefore)
            .OrderBy(r => r.CreatedAt).ThenBy(r => r.Id)
            .Take(maxCount)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        return [.. rows.Select(ToEntry)];
    }

    private static bool IsUniqueViolation(DbUpdateException ex, string constraint) =>
        ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg && pg.ConstraintName == constraint;

    private static LedgerEntryHistoryRow History(
        long entryId, string? oldStatus, string newStatus, string? reason, string changedBy, DateTimeOffset at) => new()
        {
            LedgerEntryId = entryId,
            OldStatus = oldStatus,
            NewStatus = newStatus,
            Reason = reason,
            ChangedBy = changedBy,
            ChangedAt = at,
        };

    private static LedgerEntryRow ToRow(NewLedgerEntry entry, DateTimeOffset now) => new()
    {
        ToastTransactionId = entry.ToastTransactionId,
        PropertyId = entry.PropertyId,
        EntryType = LedgerNames.Text(entry.EntryType),
        ValueKind = LedgerNames.Text(entry.ValueKind),
        Origin = LedgerNames.Text(entry.Origin),
        Status = LedgerNames.Text(entry.Status),
        StatusReason = entry.StatusReason,
        ProviderKey = entry.Player.PlayerSystem,
        ProviderPlayerId = entry.Player.PlayerKey,
        ProviderAccountId = entry.ProviderAccountId,
        IdempotencyKey = entry.IdempotencyKey,
        OriginalEntryId = entry.OriginalEntryId,
        OfferIdentifier = entry.OfferIdentifier,
        AppliedDiscountGuid = entry.AppliedDiscountGuid,
        Amount = entry.Amount.Amount,
        Points = entry.Points,
        PointsPerDollar = entry.PointsPerDollar,
        EligibleTotal = entry.EligibleTotal?.Amount,
        ToastBusinessDate = entry.ToastBusinessDate,
        GamingDate = entry.GamingDate,
        CreatedAt = now,
        UpdatedAt = now,
    };

    private static ToastTransactionRecord ToRecord(ToastTransactionRow row) => new()
    {
        Id = row.Id,
        TransactionGuid = row.ToastTransactionGuid,
        TransactionType = ToastWireNames.TryParse<LoyaltyTransactionType>(row.TransactionType, out var type)
            ? type
            : throw new InvalidOperationException($"Unknown transaction type in toast_transaction {row.Id}."),
        IdentifierHash = row.IdentifierHash is { } hash && row.IdentifierHashKeyId is { } keyId ? new IdentifierHash(keyId, hash) : null,
        Player = row.ProviderKey is { } system && row.ProviderPlayerId is { } player ? new PlayerRef(system, player) : null,
        Status = LedgerNames.Parse<ToastTransactionStatus>(row.Status),
        ResponseHttpStatus = row.ResponseHttpStatus,
        ResponseBody = row.ResponseBody,
    };

    private static LedgerEntry ToEntry(LedgerEntryRow row) => new()
    {
        Id = row.Id,
        ToastTransactionId = row.ToastTransactionId,
        PropertyId = row.PropertyId,
        EntryType = LedgerNames.Parse<LedgerEntryType>(row.EntryType),
        ValueKind = LedgerNames.Parse<LedgerValueKind>(row.ValueKind),
        Origin = LedgerNames.Parse<LedgerEntryOrigin>(row.Origin),
        Status = LedgerNames.Parse<LedgerEntryStatus>(row.Status),
        StatusReason = row.StatusReason,
        Player = new PlayerRef(row.ProviderKey, row.ProviderPlayerId),
        ProviderAccountId = row.ProviderAccountId,
        IdempotencyKey = row.IdempotencyKey,
        ProviderTransactionId = row.ProviderTransactionId,
        OriginalEntryId = row.OriginalEntryId,
        Amount = Money.FromDollars(row.Amount),
        Points = row.Points,
        NeedsReview = row.NeedsReview,
        CreatedAt = row.CreatedAt,
    };
}
