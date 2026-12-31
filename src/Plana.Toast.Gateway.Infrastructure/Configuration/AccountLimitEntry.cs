namespace Plana.Toast.Gateway.Infrastructure.Configuration;

/// <summary>The limits of one club rank: <c>…:Ranks:&lt;rank name&gt;</c> (D-49).</summary>
public sealed class AccountLimitEntry
{
    /// <summary>Most one redemption may take.</summary>
    public decimal? PerTransaction { get; set; }

    /// <summary>Most a player of the rank may take in one gaming day.</summary>
    public decimal? Daily { get; set; }
}
