namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>What created a ledger entry.</summary>
public enum LedgerEntryOrigin
{
    /// <summary>A Toast loyalty request.</summary>
    Toast,

    /// <summary>The intraday refund safety net (UC-04).</summary>
    SafetyNet,

    /// <summary>Nightly reconciliation (UC-04).</summary>
    Reconciliation,

    /// <summary>An administrator.</summary>
    Manual,
}
