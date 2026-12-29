using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Tests.Shared;

namespace Plana.Toast.Gateway.Application.Tests;

/// <summary>The in-memory double must behave like a real adapter, or handler tests prove nothing.</summary>
public sealed class InMemoryValuePostingContractTests : ValuePostingContractTests
{
    protected override PlayerRef KnownPlayer { get; } = new(InMemoryPlayerLookup.SystemKey, "900000601");

    protected override IValuePosting Working() => new InMemoryValuePosting();

    protected override IValuePosting Unavailable() => new InMemoryValuePosting { IsDown = true };
}
