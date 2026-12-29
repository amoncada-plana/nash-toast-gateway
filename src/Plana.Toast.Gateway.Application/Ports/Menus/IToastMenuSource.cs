using Plana.Toast.Gateway.Application.Common;

namespace Plana.Toast.Gateway.Application.Ports.Menus;

/// <summary>Reads a restaurant's menus from Toast (Menus V2, T-57, T-59). Used by the background sync only, never on the hot path.</summary>
public interface IToastMenuSource
{
    /// <summary>When the restaurant's menu was last published (<c>/metadata</c> <c>lastUpdated</c>). Failures: <see cref="MenuErrors"/>.</summary>
    Task<Result<string>> GetLastUpdatedAsync(string restaurantExternalId, CancellationToken cancellationToken);

    /// <summary>Every item of every menu group with its tags (<c>/menus</c>). Failures: <see cref="MenuErrors"/>.</summary>
    Task<Result<ToastMenu>> GetMenuAsync(string restaurantExternalId, CancellationToken cancellationToken);
}
