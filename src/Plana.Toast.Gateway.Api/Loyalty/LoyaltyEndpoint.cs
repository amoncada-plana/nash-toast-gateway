using System.Diagnostics;
using System.Text.Json;

using FluentValidation;

using Microsoft.Extensions.Options;

using Plana.Toast.Gateway.Api.Inbound;
using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Loyalty;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Contracts.Toast;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Api.Loyalty;

/// <summary>
/// <c>POST /toast/loyalty</c>: authenticate, route to the property, validate, dispatch, answer. Never answers 3xx
/// (D-31). Logs codes and Toast identifiers only, never the body.
/// </summary>
internal sealed partial class LoyaltyEndpoint(
    IInboundAuthenticator authenticator,
    IPropertySettingsProvider properties,
    IValidator<LoyaltyTransaction> validator,
    LoyaltyDispatcher dispatcher,
    IOptions<ToastInboundOptions> options,
    TimeProvider timeProvider,
    ILogger<LoyaltyEndpoint> logger)
{
    /// <summary>Route of the endpoint.</summary>
    public const string Route = "/toast/loyalty";

    private const int MaxHeaderLength = 100;

    /// <summary>Handles one request.</summary>
    public async Task<IResult> HandleAsync(HttpContext context)
    {
        var started = timeProvider.GetTimestamp();

        // Checked first, so nothing an unauthenticated caller sends is read or logged.
        if (!authenticator.IsAuthenticated(context.Request))
        {
            LogUnauthenticated(logger);
            return Reply(LoyaltyErrors.InvalidApiKey);
        }

        var transactionGuid = Header(context, ToastHeaders.TransactionGuid);
        var typeName = Header(context, ToastHeaders.TransactionType);
        using var scope = logger.BeginScope(new Dictionary<string, object?> { ["CorrelationId"] = transactionGuid });
        using var deadline = new CancellationTokenSource(options.Value.RequestDeadline, timeProvider);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(deadline.Token, context.RequestAborted);

        Result<LoyaltyTransactionResponse> result;
        try
        {
            result = await ProcessAsync(context, transactionGuid, typeName, linked.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (linked.IsCancellationRequested)
        {
            result = Result<LoyaltyTransactionResponse>.Failure(PlayerErrors.SystemUnavailable);
        }
        catch (Exception ex)
        {
            LogUnexpected(logger, ex, typeName);
            return Results.StatusCode(StatusCodes.Status500InternalServerError);
        }

        LogCompleted(logger, typeName, result.IsSuccess ? "accepted" : result.Error.Code,
            (long)timeProvider.GetElapsedTime(started).TotalMilliseconds);

        return result.IsSuccess ? Json(result.Value, StatusCodes.Status200OK) : Reply(result.Error);
    }

    private async Task<Result<LoyaltyTransactionResponse>> ProcessAsync(
        HttpContext context, string? transactionGuid, string? typeName, CancellationToken cancellationToken)
    {
        // Unknown or unsupported types are answered before anything else is looked at (D-22).
        if (!ToastWireNames.TryParse<LoyaltyTransactionType>(typeName, out var type) || !dispatcher.Supports(type))
        {
            return Failure(LoyaltyErrors.UnsupportedType);
        }

        if (transactionGuid is null)
        {
            return Failure(LoyaltyErrors.InvalidRequest);
        }

        var restaurant = Header(context, ToastHeaders.RestaurantExternalId);
        var property = restaurant is null
            ? null
            : await properties.FindByRestaurantAsync(restaurant, cancellationToken).ConfigureAwait(false);
        if (property is null)
        {
            return Failure(LoyaltyErrors.UnknownRestaurant);
        }

        var transaction = await ReadBodyAsync(context.Request, cancellationToken).ConfigureAwait(false);
        if (transaction is null)
        {
            LogInvalid(logger, "body");
            return Failure(LoyaltyErrors.InvalidRequest);
        }

        var validation = new ValidationContext<LoyaltyTransaction>(transaction);
        validation.RootContextData[LoyaltyTransactionValidator.HeaderType] = type;
        var checkedBody = validator.Validate(validation);
        if (!checkedBody.IsValid)
        {
            // Property names only: messages and attempted values can hold card or personal data.
            LogInvalid(logger, string.Join(',', checkedBody.Errors.Select(e => e.PropertyName)));
            return Failure(LoyaltyErrors.InvalidRequest);
        }

        return await dispatcher.DispatchAsync(type, new LoyaltyRequest(property, restaurant!, transactionGuid, transaction), cancellationToken).ConfigureAwait(false);
    }

    private static async Task<LoyaltyTransaction?> ReadBodyAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await JsonSerializer
                .DeserializeAsync(request.Body, LoyaltyJsonContext.Default.LoyaltyTransaction, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is JsonException or BadHttpRequestException)
        {
            return null; // Not logged with details: parser messages can quote the body.
        }
    }

    private static string? Header(HttpContext context, string name) =>
        context.Request.Headers[name] is [{ Length: > 0 and <= MaxHeaderLength } value] && !string.IsNullOrWhiteSpace(value) ? value : null;

    private static Result<LoyaltyTransactionResponse> Failure(Error error) => Result<LoyaltyTransactionResponse>.Failure(error);

    private static IResult Reply(Error error)
    {
        var reply = LoyaltyErrorCatalogue.Map(error);
        return reply.Status is { } status
            ? Json(new LoyaltyTransactionResponse { TransactionStatus = status }, reply.HttpStatus)
            : Results.StatusCode(reply.HttpStatus);
    }

    private static IResult Json(LoyaltyTransactionResponse response, int statusCode) =>
        Results.Json(response, LoyaltyJsonContext.Default.LoyaltyTransactionResponse, statusCode: statusCode);

    [LoggerMessage(EventId = 2000, Level = LogLevel.Warning, Message = "Loyalty request refused: missing or invalid API key.")]
    private static partial void LogUnauthenticated(ILogger logger);

    [LoggerMessage(EventId = 2001, Level = LogLevel.Information,
        Message = "Loyalty {TransactionType} finished: {Outcome} in {ElapsedMs} ms.")]
    private static partial void LogCompleted(ILogger logger, string? transactionType, string outcome, long elapsedMs);

    [LoggerMessage(EventId = 2002, Level = LogLevel.Warning, Message = "Loyalty request is not valid: {Fields}.")]
    private static partial void LogInvalid(ILogger logger, string fields);

    [LoggerMessage(EventId = 2003, Level = LogLevel.Error, Message = "Loyalty {TransactionType} failed unexpectedly.")]
    private static partial void LogUnexpected(ILogger logger, Exception exception, string? transactionType);
}
