using Plana.Toast.Gateway.Application.Common;

namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>Expected ledger outcomes. Messages are for logs only.</summary>
public static class LedgerErrors
{
    public static readonly Error DuplicatePostingId = new("ledger.duplicate_posting_id", "The posting key is already used.");
    public static readonly Error AlreadyCredited = new("ledger.already_credited", "The debit already has a credit.");
    public static readonly Error NotFound = new("ledger.not_found", "The ledger entry does not exist.");
    public static readonly Error StatusConflict = new("ledger.status_conflict", "The entry no longer has the expected status.");
    public static readonly Error InvalidStatusChange = new("ledger.invalid_status_change", "This status change is not allowed.");
    public static readonly Error PlayerMismatch = new("ledger.player_mismatch", "A repeated Toast transaction names another player.");
}
