using Plana.Toast.Gateway.Application.Ports.Menus;

namespace Plana.Toast.Gateway.Tests.Shared;

/// <summary>Menu tags of every restaurant; untagged by default. Linked into the test projects that need it.</summary>
internal sealed class InMemoryMenuEligibility : IMenuEligibilitySource
{
    /// <summary>The menu returned; null = never read.</summary>
    public MenuEligibility? Eligibility { get; set; } = MenuEligibility.Untagged;

    /// <summary>Restaurant of the last call.</summary>
    public string? AskedFor { get; private set; }

    public Task<MenuEligibility?> FindAsync(string restaurantExternalId, CancellationToken cancellationToken)
    {
        AskedFor = restaurantExternalId;
        return Task.FromResult(Eligibility);
    }
}
