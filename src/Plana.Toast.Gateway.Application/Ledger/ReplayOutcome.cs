namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>What to do with a Toast request that posts value.</summary>
public enum ReplayOutcome
{
    /// <summary>First time: process it.</summary>
    Process,

    /// <summary>Repeat of a completed request for the same player: return the saved answer.</summary>
    Replay,

    /// <summary>Repeat of a request still being processed: do not process it again.</summary>
    InProgress,
}
