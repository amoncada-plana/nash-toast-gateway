using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>
/// The ledger (ledger-schema-proposal.md). The store enforces uniqueness; the rules of use live in the Application layer.
/// </summary>
public interface ILedgerStore
{
    /// <summary>The recorded Toast request with this GUID and type, or null.</summary>
    Task<ToastTransactionRecord?> FindTransactionAsync(
        string transactionGuid, LoyaltyTransactionType transactionType, CancellationToken cancellationToken);

    /// <summary>Records a Toast request, or returns the one already recorded with the same GUID and type (D-05).</summary>
    Task<ToastTransactionStart> StartTransactionAsync(NewToastTransaction transaction, CancellationToken cancellationToken);

    /// <summary>Saves the answer of a Toast request, so a repeat gets it back unchanged (D-23).</summary>
    Task CompleteTransactionAsync(long transactionId, int httpStatus, string? body, CancellationToken cancellationToken);

    /// <summary>
    /// Records a debit or credit with its first history row. Fails with <see cref="LedgerErrors.DuplicatePostingId"/> or
    /// <see cref="LedgerErrors.AlreadyCredited"/> (a debit has at most one credit that is not FAILED).
    /// </summary>
    Task<Result<LedgerEntry>> AddEntryAsync(NewLedgerEntry entry, CancellationToken cancellationToken);

    /// <summary>
    /// Changes the status and adds a history row, only if the entry still has the expected status. Fails with
    /// <see cref="LedgerErrors.InvalidStatusChange"/>, <see cref="LedgerErrors.StatusConflict"/> or <see cref="LedgerErrors.NotFound"/>.
    /// </summary>
    Task<Result<LedgerEntry>> ChangeStatusAsync(LedgerStatusChange change, CancellationToken cancellationToken);

    /// <summary>The entry, or null.</summary>
    Task<LedgerEntry?> FindEntryAsync(long entryId, CancellationToken cancellationToken);

    /// <summary>PENDING entries created before <paramref name="createdBefore"/>, oldest first, for crash recovery (D-27).</summary>
    Task<IReadOnlyList<LedgerEntry>> ListPendingAsync(DateTimeOffset createdBefore, int maxCount, CancellationToken cancellationToken);
}
