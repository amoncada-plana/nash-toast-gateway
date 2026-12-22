namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>Result of recording a Toast request.</summary>
/// <param name="Created">False when the same GUID and type were already recorded.</param>
/// <param name="Transaction">The new record, or the one already there.</param>
public sealed record ToastTransactionStart(bool Created, ToastTransactionRecord Transaction);
