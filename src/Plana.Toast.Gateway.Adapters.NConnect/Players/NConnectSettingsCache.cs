namespace Plana.Toast.Gateway.Adapters.NConnect.Players;

/// <summary>
/// Last good OASIS settings, kept in memory and refreshed in the background, never on the hot path. Null until read.
/// </summary>
internal sealed class NConnectSettingsCache
{
    private TimeZoneInfo? _timeZone;
    private int _pointsPerDollar;

    /// <summary>Points per dollar (<c>PtsPerDollar</c>, O-37), already checked against D-33.</summary>
    public int? PointsPerDollar
    {
        get => Volatile.Read(ref _pointsPerDollar) is > 0 and var rate ? rate : null;
        set => Volatile.Write(ref _pointsPerDollar, value ?? 0);
    }

    /// <summary>Time zone of nConnect dates (<c>Server.TimeZone</c>, V-14).</summary>
    public TimeZoneInfo? TimeZone
    {
        get => Volatile.Read(ref _timeZone);
        set => Volatile.Write(ref _timeZone, value);
    }
}
