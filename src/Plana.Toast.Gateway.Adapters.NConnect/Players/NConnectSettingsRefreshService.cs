using System.Globalization;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using Plana.Toast.Gateway.Application.Players;

namespace Plana.Toast.Gateway.Adapters.NConnect.Players;

/// <summary>
/// Reads the OASIS settings the gateway needs, by name only (O-46), at startup and every 15 minutes. An invalid rate
/// keeps the last good one and is logged as an error (D-33).
/// </summary>
internal sealed partial class NConnectSettingsRefreshService(
    IServiceScopeFactory scopes,
    NConnectSettingsCache cache,
    TimeProvider timeProvider,
    ILogger<NConnectSettingsRefreshService> logger) : BackgroundService
{
    internal const string PointsPerDollarSetting = "PtsPerDollar";
    internal const string TimeZoneSetting = "Server.TimeZone";

    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (true)
            {
                bool complete;
                await using (var scope = scopes.CreateAsyncScope())
                {
                    complete = await RefreshAsync(scope.ServiceProvider.GetRequiredService<NConnectClient>(), stoppingToken)
                        .ConfigureAwait(false);
                }

                await Task.Delay(complete ? RefreshInterval : RetryInterval, timeProvider, stoppingToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
    }

    /// <summary>Refreshes the cache once. Returns false when a setting could not be read or is not usable.</summary>
    internal async Task<bool> RefreshAsync(NConnectClient client, CancellationToken cancellationToken)
    {
        var rate = await client.GetSettingAsync(PointsPerDollarSetting, cancellationToken).ConfigureAwait(false);
        var zone = await client.GetSettingAsync(TimeZoneSetting, cancellationToken).ConfigureAwait(false);

        var rateIsValid = int.TryParse(rate.Value?.SettingValue, NumberStyles.None, CultureInfo.InvariantCulture, out var pointsPerDollar)
            && PointsConversion.IsValidRate(pointsPerDollar);
        if (rateIsValid)
        {
            cache.PointsPerDollar = pointsPerDollar;
        }
        else if (rate.Outcome == NConnectOutcome.Found)
        {
            LogInvalidSetting(logger, PointsPerDollarSetting);
        }

        var zoneIsValid = TimeZoneInfo.TryFindSystemTimeZoneById(zone.Value?.SettingValue ?? string.Empty, out var timeZone);
        if (zoneIsValid)
        {
            cache.TimeZone = timeZone;
        }
        else if (zone.Outcome == NConnectOutcome.Found)
        {
            LogInvalidSetting(logger, TimeZoneSetting);
        }

        return rateIsValid && zoneIsValid;
    }

    [LoggerMessage(EventId = 1210, Level = LogLevel.Error,
        Message = "OASIS setting {SettingName} has an unusable value; the last good value is kept.")]
    private static partial void LogInvalidSetting(ILogger logger, string settingName);
}
