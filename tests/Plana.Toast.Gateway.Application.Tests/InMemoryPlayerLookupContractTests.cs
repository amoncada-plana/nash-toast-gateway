using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Tests.Shared;

namespace Plana.Toast.Gateway.Application.Tests;

/// <summary>The fake must behave like a real adapter, or the handler tests prove nothing.</summary>
public sealed class InMemoryPlayerLookupContractTests : PlayerLookupContractTests
{
    protected override IPlayerLookup WithKnownPlayer()
    {
        var lookup = new InMemoryPlayerLookup();
        lookup.Add(KnownCard, InMemoryPlayerLookup.Player(KnownPlayerKey), KnownPrintedNumber);
        return lookup;
    }

    protected override IPlayerLookup Unavailable() => new InMemoryPlayerLookup { IsDown = true };
}
