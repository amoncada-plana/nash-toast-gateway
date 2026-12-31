namespace Plana.Toast.Gateway.Adapters.NConnect.Players;

/// <summary>
/// Last good OASIS settings, kept in memory and refreshed in the background, never on the hot path. Null until read.
/// </summary>
internal sealed class NConnectSettingsCache
{
    private TimeZoneInfo? _timeZone;
    private int _pointsPerDollar;
    private long _rolloverTicks = -1;

    /// <summary>Points per dollar (<c>PtsPerDollar</c>, O-37), already checked against D-33.</summary>
    public int? PointsPerDollar
    {
        get => Volatile.Read(ref _pointsPerDollar) is > 0 and var rate ? rate : null;
        set => Volatile.Write(ref _pointsPerDollar, value ?? 0);
    }

    /// <summary>
    /// Time of day the OASIS gaming day starts, in <see cref="TimeZone"/> (<c>TimeRollover</c>, e.g. <c>3:00 AM</c>, V-14;
    /// D-49 (3)). Null until read.
    /// </summary>
    public TimeSpan? GamingDayRollover
    {
        get => Volatile.Read(ref _rolloverTicks) is >= 0 and var ticks ? TimeSpan.FromTicks(ticks) : null;
        set => Volatile.Write(ref _rolloverTicks, value?.Ticks ?? -1);
    }

    /// <summary>Time zone of nConnect dates (<c>Server.TimeZone</c>, V-14).</summary>
    public TimeZoneInfo? TimeZone
    {
        get => Volatile.Read(ref _timeZone);
        set => Volatile.Write(ref _timeZone, value);
    }

    /// <summary>
    /// Start of the current gaming day in nConnect server local time, the clock of its transaction dates (V-14); null until
    /// the time zone and the rollover time are read.
    /// </summary>
    public DateTime? GamingDayStart(DateTimeOffset utcNow)
    {
        if (TimeZone is not { } zone || GamingDayRollover is not { } rollover)
        {
            return null;
        }

        var local = TimeZoneInfo.ConvertTime(utcNow, zone).DateTime;
        var start = local.Date + rollover;
        return local >= start ? start : start.AddDays(-1);
    }
}
