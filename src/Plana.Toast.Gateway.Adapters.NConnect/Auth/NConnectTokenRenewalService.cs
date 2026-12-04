using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Plana.Toast.Gateway.Adapters.NConnect.Auth;

/// <summary>
/// Keeps a valid nConnect token in <see cref="NConnectTokenCache"/> (D-07): fetches one at startup, renews it
/// <see cref="NConnectOptions.RenewBeforeExpiry"/> before expiry, and retries quickly with backoff on failure.
/// </summary>
internal sealed partial class NConnectTokenRenewalService(
    NConnectTokenClient client,
    NConnectTokenCache cache,
    IOptions<NConnectOptions> options,
    TimeProvider timeProvider,
    ILogger<NConnectTokenRenewalService> logger) : BackgroundService
{
    internal static readonly TimeSpan MinimumDelay = TimeSpan.FromSeconds(1);
    internal static readonly TimeSpan MaximumRetryDelay = TimeSpan.FromSeconds(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var failures = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            TimeSpan delay;
            try
            {
                var token = await client.RequestTokenAsync(stoppingToken).ConfigureAwait(false);
                cache.Set(token);
                failures = 0;
                delay = NextRenewalDelay(token.ExpiresAt, timeProvider.GetUtcNow(), options.Value.RenewBeforeExpiry);
                LogRenewed(logger, token.ExpiresAt);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex) when (ex is NConnectAuthenticationException or HttpRequestException or OperationCanceledException)
            {
                failures++;
                delay = RetryDelay(failures);
                LogRenewalFailed(logger, ex.GetType().Name, failures, delay);
            }

            try
            {
                await Task.Delay(delay, timeProvider, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    /// <summary>Time to wait before renewing: expiry minus the renewal margin, never less than one second.</summary>
    internal static TimeSpan NextRenewalDelay(DateTimeOffset expiresAt, DateTimeOffset now, TimeSpan renewBeforeExpiry)
    {
        var delay = expiresAt - renewBeforeExpiry - now;
        return delay < MinimumDelay ? MinimumDelay : delay;
    }

    /// <summary>Exponential backoff after consecutive failures: 1, 2, 4, 8, then 10 s.</summary>
    internal static TimeSpan RetryDelay(int consecutiveFailures)
    {
        var seconds = Math.Pow(2, Math.Clamp(consecutiveFailures - 1, 0, 10));
        var delay = TimeSpan.FromSeconds(seconds);
        return delay > MaximumRetryDelay ? MaximumRetryDelay : delay;
    }

    [LoggerMessage(EventId = 1100, Level = LogLevel.Debug, Message = "nConnect token renewed; expires at {ExpiresAt:O}.")]
    private static partial void LogRenewed(ILogger logger, DateTimeOffset expiresAt);

    [LoggerMessage(EventId = 1101, Level = LogLevel.Warning,
        Message = "nConnect token renewal failed ({ErrorType}), attempt {Failures}; retrying in {Delay}.")]
    private static partial void LogRenewalFailed(ILogger logger, string errorType, int failures, TimeSpan delay);
}
