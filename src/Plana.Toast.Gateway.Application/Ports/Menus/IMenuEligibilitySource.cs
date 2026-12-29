namespace Plana.Toast.Gateway.Application.Ports.Menus;

/// <summary>
/// The last good copy of a restaurant's menu tags, synced from Toast (D-13; ledger-schema-proposal.md Part 2). Never calls
/// Toast on the hot path.
/// </summary>
public interface IMenuEligibilitySource
{
    /// <summary>The restaurant's menu tags; null when its menu was never read, which means no offers (D-13).</summary>
    Task<MenuEligibility?> FindAsync(string restaurantExternalId, CancellationToken cancellationToken);
}
