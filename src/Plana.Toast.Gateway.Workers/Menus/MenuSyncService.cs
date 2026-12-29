using Microsoft.Extensions.Options;

using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Menus;

namespace Plana.Toast.Gateway.Workers.Menus;

/// <summary>
/// Keeps each allowed restaurant's menu copy fresh (P1.5.2, D-13), so Toast requests never wait on Toast. Restaurants are
/// synced one at a time, which keeps the job far below Toast's rate limits (T-34). A failure is logged and recorded; the last
/// good copy stays.
/// </summary>
internal sealed partial class MenuSyncService(
    IServiceScopeFactory scopes,
    IOptions<MenuSyncOptions> options,
    TimeProvider clock,
    ILogger<MenuSyncService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled)
        {
            LogDisabled(logger);
            return;
        }

        try
        {
            while (true)
            {
                await RunOnceAsync(stoppingToken).ConfigureAwait(false);
                await Task.Delay(options.Value.Interval, clock, stoppingToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
    }

    /// <summary>Syncs every allowed restaurant once.</summary>
    internal async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var restaurants = await scope.ServiceProvider.GetRequiredService<IPropertySettingsProvider>()
            .ListRestaurantsAsync(cancellationToken).ConfigureAwait(false);

        foreach (var restaurant in restaurants)
        {
            // A fresh scope per restaurant: one DbContext per sync.
            await using var restaurantScope = scopes.CreateAsyncScope();
            var sync = restaurantScope.ServiceProvider.GetRequiredService<MenuSync>();
            try
            {
                var result = await sync.SyncAsync(restaurant, cancellationToken).ConfigureAwait(false);
                if (result.Error is { } error)
                {
                    LogFailed(logger, restaurant.RestaurantExternalId, error.Code, error.Message);
                }
                else if (result.IsUpdated)
                {
                    LogUpdated(logger, restaurant.RestaurantExternalId, result.ItemCount);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                // E.g. the database is down: keep going with the next restaurant, try again next run.
                LogCrashed(logger, ex, restaurant.RestaurantExternalId);
            }
        }
    }

    [LoggerMessage(EventId = 1300, Level = LogLevel.Warning, Message = "Menu sync is disabled (MenuSync:Enabled); no offers until a menu is read (D-13).")]
    private static partial void LogDisabled(ILogger logger);

    [LoggerMessage(EventId = 1301, Level = LogLevel.Information, Message = "Menu of restaurant {RestaurantExternalId} updated: {ItemCount} item rows.")]
    private static partial void LogUpdated(ILogger logger, string restaurantExternalId, int itemCount);

    [LoggerMessage(EventId = 1302, Level = LogLevel.Warning,
        Message = "Menu sync of restaurant {RestaurantExternalId} failed ({ErrorCode}: {ErrorMessage}); the last good copy is kept.")]
    private static partial void LogFailed(ILogger logger, string restaurantExternalId, string errorCode, string errorMessage);

    [LoggerMessage(EventId = 1303, Level = LogLevel.Error, Message = "Menu sync of restaurant {RestaurantExternalId} crashed; the last good copy is kept.")]
    private static partial void LogCrashed(ILogger logger, Exception exception, string restaurantExternalId);
}
