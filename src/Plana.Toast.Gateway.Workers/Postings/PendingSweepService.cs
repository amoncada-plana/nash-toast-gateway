using Microsoft.Extensions.Options;

using Plana.Toast.Gateway.Application.Ledger;

namespace Plana.Toast.Gateway.Workers.Postings;

/// <summary>
/// Runs the PENDING sweeper at startup and then every <see cref="PendingSweepOptions.Interval"/> (D-27). A failed run is
/// logged and tried again at the next one. Logs ledger entry ids only, never player data.
/// </summary>
internal sealed partial class PendingSweepService(
    IServiceScopeFactory scopes,
    IOptions<PendingSweepOptions> options,
    TimeProvider clock,
    ILogger<PendingSweepService> logger) : BackgroundService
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

    /// <summary>One sweep; never throws except on shutdown.</summary>
    internal async Task<SweepResult?> RunOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var result = await scope.ServiceProvider.GetRequiredService<PendingPostingSweeper>()
                .SweepAsync(options.Value.GracePeriod, options.Value.BatchSize, cancellationToken).ConfigureAwait(false);

            foreach (var id in result.PostedLate)
            {
                LogPostedLate(logger, id);
            }

            foreach (var id in result.CannotLookUp)
            {
                LogCannotLookUp(logger, id);
            }

            if (result.Total > 0)
            {
                LogSwept(logger, result.PostedLate.Count, result.NotPosted.Count, result.StillUnknown.Count, result.CannotLookUp.Count);
            }

            return result;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // E.g. the database is down: try again at the next run.
            LogCrashed(logger, ex);
            return null;
        }
    }

    [LoggerMessage(EventId = 1400, Level = LogLevel.Warning,
        Message = "PENDING sweeper is disabled (PendingSweep:Enabled); postings that timed out stay unresolved (D-27).")]
    private static partial void LogDisabled(ILogger logger);

    [LoggerMessage(EventId = 1401, Level = LogLevel.Information,
        Message = "PENDING sweep: {PostedLate} posted late, {NotPosted} not posted, {StillUnknown} still unknown, {CannotLookUp} cannot be looked up.")]
    private static partial void LogSwept(ILogger logger, int postedLate, int notPosted, int stillUnknown, int cannotLookUp);

    [LoggerMessage(EventId = 1402, Level = LogLevel.Warning,
        Message = "Ledger entry {EntryId} was posted in the player system after its Toast request answered without it: flagged for "
            + "review; the value must be returned to the player (D-29).")]
    private static partial void LogPostedLate(ILogger logger, long entryId);

    [LoggerMessage(EventId = 1403, Level = LogLevel.Error,
        Message = "Ledger entry {EntryId} is PENDING but cannot be looked up (no posting key, account or known property); a person must resolve it.")]
    private static partial void LogCannotLookUp(ILogger logger, long entryId);

    [LoggerMessage(EventId = 1404, Level = LogLevel.Error, Message = "PENDING sweep failed; trying again at the next run.")]
    private static partial void LogCrashed(ILogger logger, Exception exception);
}
