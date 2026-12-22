using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>A recorded debit or credit.</summary>
public sealed record LedgerEntry
{
    /// <summary>Ledger id.</summary>
    public required long Id { get; init; }

    /// <summary>Toast request that caused it, if any.</summary>
    public long? ToastTransactionId { get; init; }

    /// <summary>Property.</summary>
    public required string PropertyId { get; init; }

    /// <summary>Debit or credit.</summary>
    public required LedgerEntryType EntryType { get; init; }

    /// <summary>Points or comps.</summary>
    public required LedgerValueKind ValueKind { get; init; }

    /// <summary>What created it.</summary>
    public required LedgerEntryOrigin Origin { get; init; }

    /// <summary>Current status.</summary>
    public required LedgerEntryStatus Status { get; init; }

    /// <summary>Reason of the last status, if any.</summary>
    public string? StatusReason { get; init; }

    /// <summary>The player. Never logged (D-43).</summary>
    public required PlayerRef Player { get; init; }

    /// <summary>Account in the player system.</summary>
    public string? ProviderAccountId { get; init; }

    /// <summary>Key sent to the player system.</summary>
    public string? IdempotencyKey { get; init; }

    /// <summary>Transaction id returned by the player system.</summary>
    public string? ProviderTransactionId { get; init; }

    /// <summary>Credits only: the debit being returned.</summary>
    public long? OriginalEntryId { get; init; }

    /// <summary>Dollars.</summary>
    public required Money Amount { get; init; }

    /// <summary>Points posted, points entries only.</summary>
    public long? Points { get; init; }

    /// <summary>Flagged for the reconciliation review queue, e.g. a negative balance after posting (D-36).</summary>
    public required bool NeedsReview { get; init; }

    /// <summary>When it was recorded (UTC).</summary>
    public required DateTimeOffset CreatedAt { get; init; }

    /// <inheritdoc />
    public override string ToString() => $"{nameof(LedgerEntry)}({Id}, {EntryType}, {ValueKind}, {Status})";
}
