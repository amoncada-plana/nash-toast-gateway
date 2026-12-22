namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>Direction of a ledger entry.</summary>
public enum LedgerEntryType
{
    /// <summary>Value taken from the player.</summary>
    Debit,

    /// <summary>Value returned to the player; always refers to its debit.</summary>
    Credit,
}
