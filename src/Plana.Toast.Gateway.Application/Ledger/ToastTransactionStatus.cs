namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>Processing state of a recorded Toast request.</summary>
public enum ToastTransactionStatus
{
    /// <summary>Received; no answer saved yet.</summary>
    Processing,

    /// <summary>Answer saved; a repeat gets it back unchanged.</summary>
    Completed,
}
