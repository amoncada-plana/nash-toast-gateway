namespace Plana.Toast.Gateway.Adapters.NConnect.Postings;

/// <summary>Result of a transaction POST. <see cref="TransactionId"/> is set for Created and Duplicate only.</summary>
internal readonly record struct NConnectPostingReply(NConnectPostingOutcome Outcome, string? TransactionId = null);
