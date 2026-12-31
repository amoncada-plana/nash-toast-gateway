namespace Plana.Toast.Gateway.Application.Configuration;

/// <summary>
/// One account's limits for a player (D-49), in the units of the account: whole points for points, dollars for comps. Null
/// = no limit of that kind, as in OASIS.
/// </summary>
/// <param name="PerTransaction">Most one redemption may take.</param>
/// <param name="Daily">Most the player may take from the account in one gaming day, at any outlet or the cage.</param>
public sealed record AccountLimit(decimal? PerTransaction, decimal? Daily)
{
    /// <summary>No limit.</summary>
    public static AccountLimit None { get; } = new(null, null);

    /// <summary>True when neither limit applies.</summary>
    public bool IsNone => PerTransaction is null && Daily is null;
}
