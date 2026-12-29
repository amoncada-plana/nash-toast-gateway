using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Ports.Menus;

using Polly.CircuitBreaker;

namespace Plana.Toast.Gateway.Infrastructure.Toast;

/// <summary>Toast Menus V2 (T-57, T-59): <c>GET menus/v2/metadata</c> and <c>GET menus/v2/menus</c>.</summary>
internal sealed class ToastMenusClient(HttpClient http) : IToastMenuSource
{
    private const string RestaurantHeader = "Toast-Restaurant-External-ID";

    public async Task<Result<string>> GetLastUpdatedAsync(string restaurantExternalId, CancellationToken cancellationToken)
    {
        var answer = await GetAsync(
            "menus/v2/metadata", restaurantExternalId, ToastApiJsonContext.Default.ToastMetadataResponse, notFound: null, cancellationToken)
            .ConfigureAwait(false);
        if (answer.IsFailure)
        {
            return Result<string>.Failure(answer.Error);
        }

        return string.IsNullOrWhiteSpace(answer.Value.LastUpdated)
            ? Result<string>.Failure(MenuErrors.InvalidResponse with { Message = "The /metadata answer has no lastUpdated." })
            : Result<string>.Success(answer.Value.LastUpdated);
    }

    public async Task<Result<ToastMenu>> GetMenuAsync(string restaurantExternalId, CancellationToken cancellationToken)
    {
        // 404 = no published menu (T-59); documented for /menus only.
        var answer = await GetAsync(
            "menus/v2/menus", restaurantExternalId, ToastApiJsonContext.Default.ToastMenusResponse, MenuErrors.NotPublished, cancellationToken)
            .ConfigureAwait(false);
        return answer.IsFailure ? Result<ToastMenu>.Failure(answer.Error) : Result<ToastMenu>.Success(ToastMenuFlattener.Flatten(answer.Value));
    }

    private async Task<Result<T>> GetAsync<T>(
        string path, string restaurantExternalId, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> type, Error? notFound,
        CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, path);
            request.Headers.Add(RestaurantHeader, restaurantExternalId);
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);

            if (response.StatusCode == HttpStatusCode.NotFound && notFound is { } missing)
            {
                return Result<T>.Failure(missing);
            }

            if (response.StatusCode != HttpStatusCode.OK)
            {
                return Result<T>.Failure(MenuErrors.Unavailable with { Message = $"Toast {path} answered HTTP {(int)response.StatusCode}." });
            }

            var body = await response.Content.ReadFromJsonAsync(type, cancellationToken).ConfigureAwait(false);
            return body is null
                ? Result<T>.Failure(MenuErrors.InvalidResponse with { Message = $"Toast {path} answered an empty body." })
                : Result<T>.Success(body);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (JsonException)
        {
            return Result<T>.Failure(MenuErrors.InvalidResponse with { Message = $"Toast {path} answered a body that is not valid JSON." });
        }
        catch (Exception ex) when (ex is HttpRequestException or TimeoutException or OperationCanceledException
            or BrokenCircuitException or ToastAuthenticationException)
        {
            return Result<T>.Failure(MenuErrors.Unavailable with { Message = $"Toast {path} failed: {ex.GetType().Name}." });
        }
    }
}
