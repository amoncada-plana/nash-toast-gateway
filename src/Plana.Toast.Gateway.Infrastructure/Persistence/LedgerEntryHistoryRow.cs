namespace Plana.Toast.Gateway.Infrastructure.Persistence;

/// <summary>Table <c>ledger_entry_history</c>: one row per status change, only ever added.</summary>
internal sealed class LedgerEntryHistoryRow
{
    public long Id { get; set; }

    public long LedgerEntryId { get; set; }

    public string? OldStatus { get; set; }

    public required string NewStatus { get; set; }

    public string? Reason { get; set; }

    public required string ChangedBy { get; set; }

    public DateTimeOffset ChangedAt { get; set; }
}
