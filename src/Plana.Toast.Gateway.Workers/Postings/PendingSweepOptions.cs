namespace Plana.Toast.Gateway.Workers.Postings;

/// <summary>PENDING sweeper (D-27, D-46; P1.8.4). Section <c>PendingSweep</c>.</summary>
public sealed class PendingSweepOptions
{
    /// <summary>Configuration section.</summary>
    public const string SectionName = "PendingSweep";

    /// <summary>On by default: without it a timed-out posting is never resolved. Turn off only for maintenance.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Time between two runs. The first run starts with the service (D-27: at startup and periodically).</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// How old a PENDING entry must be before it is looked up. Longer than any Toast request (5 s), so an entry still being
    /// posted is never touched, and long enough for OASIS to finish a posting that timed out (D-46).
    /// </summary>
    public TimeSpan GracePeriod { get; set; } = TimeSpan.FromMinutes(2);

    /// <summary>Most entries looked up in one run, oldest first.</summary>
    public int BatchSize { get; set; } = 50;
}
