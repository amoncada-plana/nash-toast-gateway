namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>A status change, applied only if the entry still has <see cref="ExpectedStatus"/>.</summary>
public sealed record LedgerStatusChange
{
    /// <summary>The entry.</summary>
    public required long EntryId { get; init; }

    /// <summary>Status the caller saw; another process may have changed it since.</summary>
    public required LedgerEntryStatus ExpectedStatus { get; init; }

    /// <summary>New status.</summary>
    public required LedgerEntryStatus NewStatus { get; init; }

    /// <summary>Reason, e.g. <c>NOT_POSTED</c>.</summary>
    public string? Reason { get; init; }

    /// <summary>Transaction id from the player system, when it was posted.</summary>
    public string? ProviderTransactionId { get; init; }

    /// <summary>Flag the entry for the review queue (D-36).</summary>
    public bool NeedsReview { get; init; }

    /// <summary><c>API</c>, <c>SWEEPER</c>, <c>RECONCILIATION</c> or the administrator.</summary>
    public required string ChangedBy { get; init; }
}
