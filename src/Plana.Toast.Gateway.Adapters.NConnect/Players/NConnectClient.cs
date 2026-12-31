using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

using Microsoft.Extensions.Logging;

using Plana.Toast.Gateway.Adapters.NConnect.Auth;
using Plana.Toast.Gateway.Adapters.NConnect.Postings;

using Polly.CircuitBreaker;
using Polly.Timeout;

namespace Plana.Toast.Gateway.Adapters.NConnect.Players;

/// <summary>
/// Typed client for the nConnect reads of UC-01. Logs the operation name, HTTP status and nConnect error code only: URLs
/// contain card data and player IDs, and error bodies may contain a server stack trace (O-04).
/// </summary>
internal sealed partial class NConnectClient(HttpClient httpClient, ILogger<NConnectClient> logger)
{
    /// <summary>Searches players by the given field/value pairs, combined with commas (N-06).</summary>
    public Task<NConnectReply<NConnectPlayerPage>> SearchAsync(
        IReadOnlyList<KeyValuePair<string, string>> terms, CancellationToken cancellationToken)
    {
        var search = string.Join(',', terms.Select(t => $"{t.Key}={Uri.EscapeDataString(t.Value)}"));
        return GetAsync("player-search", $"PlayerInfo?$search={search}", NConnectJsonContext.Default.NConnectPlayerPage, cancellationToken);
    }

    /// <summary>Reads profile and balances in one call (V-11).</summary>
    public Task<NConnectReply<NConnectPlayerInfo>> GetPlayerAsync(string playerId, CancellationToken cancellationToken) =>
        GetAsync("player", $"PlayerInfo/{Uri.EscapeDataString(playerId)}?$select=accounts",
            NConnectJsonContext.Default.NConnectPlayerInfo, cancellationToken);

    /// <summary>Reads the player's stops; NotFound means none (V-11).</summary>
    public Task<NConnectReply<NConnectPlayerStop[]>> GetStopsAsync(string playerId, CancellationToken cancellationToken) =>
        GetAsync("player-stops", $"PlayerInfo/{Uri.EscapeDataString(playerId)}/PlayerStop",
            NConnectJsonContext.Default.NConnectPlayerStopArray, cancellationToken);

    /// <summary>Reads the player's cards (V-8).</summary>
    public Task<NConnectReply<NConnectPlayerCard[]>> GetCardsAsync(string playerId, CancellationToken cancellationToken) =>
        GetAsync("player-cards", $"PlayerInfo/{Uri.EscapeDataString(playerId)}/Card",
            NConnectJsonContext.Default.NConnectPlayerCardArray, cancellationToken);

    /// <summary>Reads one property setting by name (V-14).</summary>
    public Task<NConnectReply<NConnectPropertySetting>> GetSettingAsync(string settingName, CancellationToken cancellationToken) =>
        GetAsync("property-setting", $"propertyinfo/Setting/{Uri.EscapeDataString(settingName)}",
            NConnectJsonContext.Default.NConnectPropertySetting, cancellationToken);

    /// <summary>
    /// Finds a posting by its ExternalTransactionId (V-14): a plain array; NotFound (404 E20041) means it was not posted.
    /// </summary>
    public Task<NConnectReply<NConnectTransaction[]>> FindTransactionsAsync(
        string playerId, string accountId, string externalTransactionId, CancellationToken cancellationToken) =>
        GetAsync("posting-lookup",
            $"PlayerInfo/{Uri.EscapeDataString(playerId)}/Accounts/{Uri.EscapeDataString(accountId)}/Transactions/ExternalTransactions/{Uri.EscapeDataString(externalTransactionId)}",
            NConnectJsonContext.Default.NConnectTransactionArray, cancellationToken);

    /// <summary>
    /// One page of an account's transactions, newest first (V-14). <paramref name="skip"/> is the <c>$skip</c> value of the
    /// previous page's <c>NextPageLink</c>; null for the first page. NotFound means no transactions.
    /// </summary>
    public Task<NConnectReply<NConnectTransactionPage>> ListTransactionsAsync(
        string playerId, string accountId, string? skip, CancellationToken cancellationToken) =>
        GetAsync("account-transactions",
            $"PlayerInfo/{Uri.EscapeDataString(playerId)}/Accounts/{Uri.EscapeDataString(accountId)}/Transactions"
                + (skip is null ? string.Empty : $"?$skip={Uri.EscapeDataString(skip)}"),
            NConnectJsonContext.Default.NConnectTransactionPage, cancellationToken);

    private async Task<NConnectReply<T>> GetAsync<T>(
        string operation, string relativeUri, JsonTypeInfo<T> typeInfo, CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            using var response = await httpClient.GetAsync(new Uri(relativeUri, UriKind.Relative), cancellationToken).ConfigureAwait(false);

            if (response.StatusCode == HttpStatusCode.OK)
            {
                var value = await response.Content.ReadFromJsonAsync(typeInfo, cancellationToken).ConfigureAwait(false);
                if (value is not null)
                {
                    return new NConnectReply<T>(NConnectOutcome.Found, value);
                }

                LogFailed(logger, operation, (int)response.StatusCode, "empty-body");
                return default;
            }

            var errorCode = await ReadErrorCodeAsync(response, cancellationToken).ConfigureAwait(false);
            if (IsNotFound(response.StatusCode, errorCode))
            {
                return new NConnectReply<T>(NConnectOutcome.NotFound, null);
            }

            // Includes 301 for a merged player: its format is not documented, so it is not followed (O-04).
            LogFailed(logger, operation, (int)response.StatusCode, errorCode ?? "none");
            return default;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is NConnectAuthenticationException or HttpRequestException or OperationCanceledException
            or TimeoutRejectedException or BrokenCircuitException or JsonException or NotSupportedException)
        {
            // Only the type: exception messages can quote the URL or the body.
            LogNotReached(logger, operation, ex.GetType().Name);
            return default;
        }
    }

    // A 404 without one of these codes (e.g. the HTML page for an unknown route) is an error, not "no match".
    private static bool IsNotFound(HttpStatusCode status, string? errorCode) => (status, errorCode) switch
    {
        (HttpStatusCode.NotFound, "E20040" or "E20041") => true,
        (HttpStatusCode.BadRequest, "E10101") => true,
        _ => false,
    };

    /// <summary>The nConnect error code of a JSON error body (O-04); null for HTML or an unexpected body.</summary>
    internal static async Task<string?> ReadErrorCodeAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.Content.Headers.ContentType?.MediaType != "application/json")
        {
            return null;
        }

        try
        {
            var body = await response.Content
                .ReadFromJsonAsync(NConnectJsonContext.Default.NConnectErrorBody, cancellationToken).ConfigureAwait(false);
            return body?.ErrorCode is { Length: > 0 and <= 10 } code && code.All(char.IsAsciiLetterOrDigit) ? code : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    [LoggerMessage(EventId = 1200, Level = LogLevel.Warning,
        Message = "nConnect {Operation} failed with HTTP {StatusCode}, error code {ErrorCode}.")]
    private static partial void LogFailed(ILogger logger, string operation, int statusCode, string errorCode);

    [LoggerMessage(EventId = 1201, Level = LogLevel.Warning, Message = "nConnect {Operation} got no usable answer ({ErrorType}).")]
    private static partial void LogNotReached(ILogger logger, string operation, string errorType);
}
