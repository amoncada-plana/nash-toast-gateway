namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>Outcome of <see cref="ToastReplayGuard"/>.</summary>
/// <param name="Outcome">What to do.</param>
/// <param name="Transaction">The recorded request.</param>
public sealed record ReplayDecision(ReplayOutcome Outcome, ToastTransactionRecord Transaction);
