namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>Status of a ledger entry (ledger-schema-proposal.md §2.4). Allowed changes: <see cref="LedgerStatusRules"/>.</summary>
public enum LedgerEntryStatus
{
    /// <summary>Saved; the player system has not confirmed it yet. An unknown result stays here.</summary>
    Pending,

    /// <summary>Confirmed by the player system.</summary>
    Posted,

    /// <summary>A debit whose credit is posted.</summary>
    Reversed,

    /// <summary>Confirmed that the player system did not post it.</summary>
    Failed,

    /// <summary>Refused before the player system was called.</summary>
    Rejected,
}
