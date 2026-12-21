using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Tests.Shared;

namespace Plana.Toast.Gateway.Adapters.NConnect.Tests.Players;

public sealed class NConnectPlayerLookupContractTests : PlayerLookupContractTests, IDisposable
{
    private readonly NConnectSimulator _simulator = new();

    protected override IPlayerLookup WithKnownPlayer() => _simulator.WithPlayer().Lookup;

    protected override IPlayerLookup Unavailable()
    {
        _simulator.Error("PlayerInfo", 500, "");
        return _simulator.Lookup;
    }

    public void Dispose() => _simulator.Dispose();
}
