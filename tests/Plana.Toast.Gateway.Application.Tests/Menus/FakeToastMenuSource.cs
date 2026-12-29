using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Ports.Menus;

namespace Plana.Toast.Gateway.Application.Tests.Menus;

/// <summary>Plays the Toast menus API.</summary>
internal sealed class FakeToastMenuSource : IToastMenuSource
{
    public Result<string> LastUpdated { get; set; } = Result<string>.Success("v1");

    public Result<ToastMenu> Menu { get; set; } = Result<ToastMenu>.Success(new ToastMenu("v1", []));

    public int MenuCalls { get; private set; }

    public Task<Result<string>> GetLastUpdatedAsync(string restaurantExternalId, CancellationToken cancellationToken) =>
        Task.FromResult(LastUpdated);

    public Task<Result<ToastMenu>> GetMenuAsync(string restaurantExternalId, CancellationToken cancellationToken)
    {
        MenuCalls++;
        return Task.FromResult(Menu);
    }
}
