using System.Net;
using System.Net.Http.Json;

using Microsoft.Extensions.Logging;

using Plana.Toast.Gateway.Adapters.NConnect.Auth;
using Plana.Toast.Gateway.Adapters.NConnect.Players;

using Polly.CircuitBreaker;
using Polly.Timeout;

namespace Plana.Toast.Gateway.Adapters.NConnect.Postings;

/// <summary>
/// Typed client for transaction postings. Its HTTP pipeline has no retry: a posting is sent once, and an unknown outcome
/// is resolved by a lookup, never by sending it again (D-46). Logs the operation, HTTP status and nConnect error code only.
/// </summary>
internal sealed partial class NConnectPostingClient(HttpClient httpClient, ILogger<NConnectPostingClient> logger)
{
    private const string Operation = "posting";

    /// <summary>
    /// <c>POST PlayerInfo/{playerId}/Transactions?isidempotent=true</c> (O-39, V-13): 201 new, 200 duplicate; the body is
    /// plain text and the TransactionId is the last segment of the <c>Location</c> header.
    /// </summary>
    public async Task<NConnectPostingReply> PostAsync(
        string playerId, NConnectTransactionRequest transaction, CancellationToken cancellationToken)
    {
        try
        {
            using var content = JsonContent.Create(transaction, NConnectJsonContext.Default.NConnectTransactionRequest);
            using var response = await httpClient.PostAsync(
                new Uri($"PlayerInfo/{Uri.EscapeDataString(playerId)}/Transactions?isidempotent=true", UriKind.Relative),
                content,
                cancellationToken).ConfigureAwait(false);

            if (response.StatusCode is HttpStatusCode.Created or HttpStatusCode.OK)
            {
                if (TransactionIdFrom(response.Headers.Location) is { } transactionId)
                {
                    return new NConnectPostingReply(
                        response.StatusCode == HttpStatusCode.Created ? NConnectPostingOutcome.Created : NConnectPostingOutcome.Duplicate,
                        transactionId);
                }

                // Posted, but without an id it cannot be recorded: the lookup finds it.
                LogFailed(logger, Operation, (int)response.StatusCode, "no-location");
                return new NConnectPostingReply(NConnectPostingOutcome.Unknown);
            }

            var errorCode = await NConnectClient.ReadErrorCodeAsync(response, cancellationToken).ConfigureAwait(false);
            LogFailed(logger, Operation, (int)response.StatusCode, errorCode ?? "none");

            // A 400 with a business error code is a documented refusal (E10201, V-12): nothing was posted. Any other answer
            // (5xx, HTML, 401 from an expired token, ...) is not documented for postings, so it is treated as unknown.
            return response.StatusCode == HttpStatusCode.BadRequest && errorCode is not null
                ? new NConnectPostingReply(NConnectPostingOutcome.Refused)
                : new NConnectPostingReply(NConnectPostingOutcome.Unknown);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is NConnectAuthenticationException or BrokenCircuitException)
        {
            // Raised before the request leaves the gateway.
            LogNotReached(logger, Operation, ex.GetType().Name);
            return new NConnectPostingReply(NConnectPostingOutcome.NotSent);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or TimeoutRejectedException)
        {
            // Only the type: exception messages can quote the URL.
            LogNotReached(logger, Operation, ex.GetType().Name);
            return new NConnectPostingReply(NConnectPostingOutcome.Unknown);
        }
    }

    // Location: https://host/.../playerinfo/<playerId>/transactions/<TransactionId> (V-13).
    private static string? TransactionIdFrom(Uri? location)
    {
        if (location is null)
        {
            return null;
        }

        var path = location.IsAbsoluteUri ? location.AbsolutePath : location.OriginalString;
        var last = path.TrimEnd('/');
        last = last[(last.LastIndexOf('/') + 1)..];
        return last is { Length: > 0 and <= 32 } && last.All(char.IsAsciiLetterOrDigit) ? last : null;
    }

    [LoggerMessage(EventId = 1240, Level = LogLevel.Warning,
        Message = "nConnect {Operation} answered HTTP {StatusCode}, error code {ErrorCode}.")]
    private static partial void LogFailed(ILogger logger, string operation, int statusCode, string errorCode);

    [LoggerMessage(EventId = 1241, Level = LogLevel.Warning, Message = "nConnect {Operation} got no answer ({ErrorType}).")]
    private static partial void LogNotReached(ILogger logger, string operation, string errorType);
}
