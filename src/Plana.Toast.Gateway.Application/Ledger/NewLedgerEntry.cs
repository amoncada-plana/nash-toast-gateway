using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>A debit or credit to record. Saved as PENDING before the player system is called (D-27).</summary>
public sealed record NewLedgerEntry
{
    /// <summary>Toast request that caused it; null for the safety net, reconciliation or an administrator.</summary>
    public long? ToastTransactionId { get; init; }

    /// <summary>Property.</summary>
    public required string PropertyId { get; init; }

    /// <summary>Debit or credit.</summary>
    public required LedgerEntryType EntryType { get; init; }

    /// <summary>Points or comps.</summary>
    public required LedgerValueKind ValueKind { get; init; }

    /// <summary>What created it.</summary>
    public required LedgerEntryOrigin Origin { get; init; }

    /// <summary>PENDING, or REJECTED when refused before calling the player system.</summary>
    public required LedgerEntryStatus Status { get; init; }

    /// <summary>Why it was rejected, e.g. <c>PIN_PROTECTED</c>.</summary>
    public string? StatusReason { get; init; }

    /// <summary>The player. Stored as it is, never logged (D-43).</summary>
    public required PlayerRef Player { get; init; }

    /// <summary>Points or comps account in the player system.</summary>
    public string? ProviderAccountId { get; init; }

    /// <summary>Key sent to the player system (<see cref="PostingIds"/>); null when rejected before posting.</summary>
    public string? IdempotencyKey { get; init; }

    /// <summary>Credits only: the debit being returned.</summary>
    public long? OriginalEntryId { get; init; }

    /// <summary>Offer that was redeemed.</summary>
    public string? OfferIdentifier { get; init; }

    /// <summary>Discount on the Toast check (O-26).</summary>
    public string? AppliedDiscountGuid { get; init; }

    /// <summary>Dollars, always positive.</summary>
    public required Money Amount { get; init; }

    /// <summary>Points posted; points entries only.</summary>
    public long? Points { get; init; }

    /// <summary>Rate used; points entries only.</summary>
    public int? PointsPerDollar { get; init; }

    /// <summary>Eligible amount of the check when the offer was made (D-43).</summary>
    public Money? EligibleTotal { get; init; }

    /// <summary>Toast business date.</summary>
    public DateOnly? ToastBusinessDate { get; init; }

    /// <summary>Gaming day in the player system.</summary>
    public DateOnly? GamingDate { get; init; }

    /// <summary>Who creates it: <c>API</c>, <c>SWEEPER</c>, <c>RECONCILIATION</c> or the administrator.</summary>
    public required string CreatedBy { get; init; }

    /// <inheritdoc />
    public override string ToString() => $"{nameof(NewLedgerEntry)}({EntryType}, {ValueKind}, {Status})";
}
