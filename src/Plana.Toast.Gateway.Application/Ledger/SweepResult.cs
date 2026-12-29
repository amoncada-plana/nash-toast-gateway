namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>What one run of <see cref="PendingPostingSweeper"/> did, by ledger entry id.</summary>
public sealed class SweepResult
{
    /// <summary>A run that found nothing to look up.</summary>
    public static SweepResult Empty => new();

    /// <summary>Found posted: now POSTED; a Toast debit is flagged for review (D-29).</summary>
    public List<long> PostedLate { get; } = [];

    /// <summary>Confirmed not posted: now FAILED.</summary>
    public List<long> NotPosted { get; } = [];

    /// <summary>The lookup failed: still PENDING.</summary>
    public List<long> StillUnknown { get; } = [];

    /// <summary>No key, account or known property: still PENDING, needs a person.</summary>
    public List<long> CannotLookUp { get; } = [];

    /// <summary>Changed by someone else during the run.</summary>
    public List<long> Conflicts { get; } = [];

    /// <summary>Entries looked at.</summary>
    public int Total => PostedLate.Count + NotPosted.Count + StillUnknown.Count + CannotLookUp.Count + Conflicts.Count;
}
