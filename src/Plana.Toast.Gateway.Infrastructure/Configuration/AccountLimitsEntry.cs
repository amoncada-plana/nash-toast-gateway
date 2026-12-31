namespace Plana.Toast.Gateway.Infrastructure.Configuration;

/// <summary>
/// One account's limits as written in configuration: <c>Properties:&lt;id&gt;:Limits:Points</c> or <c>…:Comps</c> (D-49).
/// Points in whole points, comps in dollars. Leave a value out for no limit of that kind.
/// </summary>
public sealed class AccountLimitsEntry
{
    /// <summary>Property-wide most one redemption may take.</summary>
    public decimal? PerTransaction { get; set; }

    /// <summary>Property-wide most a player may take in one gaming day.</summary>
    public decimal? Daily { get; set; }

    /// <summary>Values per club rank name; a value left out falls back to the property-wide one.</summary>
    public IDictionary<string, AccountLimitEntry> Ranks { get; } = new Dictionary<string, AccountLimitEntry>(StringComparer.OrdinalIgnoreCase);
}
