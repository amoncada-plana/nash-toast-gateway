namespace Plana.Toast.Gateway.Application.Ports.PlayerSystem;

/// <summary>A posting the player system confirmed.</summary>
/// <param name="TransactionId">Transaction id in the player system (nConnect: OASIS TransactionId).</param>
/// <param name="IsDuplicate">The key was posted before; this is the earlier posting, not a new one.</param>
public sealed record Posting(string TransactionId, bool IsDuplicate);
