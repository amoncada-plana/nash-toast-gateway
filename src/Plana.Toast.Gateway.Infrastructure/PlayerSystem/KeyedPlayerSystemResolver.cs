using Microsoft.Extensions.DependencyInjection;

using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Infrastructure.PlayerSystem;

/// <summary>Resolves adapters through keyed DI (D-18 §7).</summary>
internal sealed class KeyedPlayerSystemResolver(IServiceProvider services) : IPlayerSystemResolver
{
    public IPlayerLookup GetLookup(string playerSystem) => services.GetRequiredKeyedService<IPlayerLookup>(playerSystem);

    public IValuePosting GetPosting(string playerSystem) => services.GetRequiredKeyedService<IValuePosting>(playerSystem);
}
