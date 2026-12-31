namespace Plana.Toast.Gateway.Infrastructure.Configuration;

/// <summary>The gateway's own limits of a property: <c>Properties:&lt;id&gt;:Limits</c> (D-48, D-49). Optional.</summary>
public sealed class PropertyLimitsEntry
{
    /// <summary>Points limits, in points.</summary>
    public AccountLimitsEntry? Points { get; set; }

    /// <summary>Comps limits, in dollars.</summary>
    public AccountLimitsEntry? Comps { get; set; }
}
