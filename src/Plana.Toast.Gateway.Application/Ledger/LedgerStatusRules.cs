namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>Which status changes a ledger entry allows. Failed, rejected and reversed entries never change again.</summary>
public static class LedgerStatusRules
{
    /// <summary>Statuses a new entry may start with.</summary>
    public static bool IsValidInitial(LedgerEntryStatus status) =>
        status is LedgerEntryStatus.Pending or LedgerEntryStatus.Rejected;

    /// <summary>True when an entry may go from <paramref name="from"/> to <paramref name="to"/>.</summary>
    public static bool CanChange(LedgerEntryType type, LedgerEntryStatus from, LedgerEntryStatus to) => (from, to) switch
    {
        (LedgerEntryStatus.Pending, LedgerEntryStatus.Posted or LedgerEntryStatus.Failed) => true,
        (LedgerEntryStatus.Posted, LedgerEntryStatus.Reversed) => type == LedgerEntryType.Debit,
        _ => false,
    };
}
