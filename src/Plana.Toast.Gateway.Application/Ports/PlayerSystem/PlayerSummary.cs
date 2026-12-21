namespace Plana.Toast.Gateway.Application.Ports.PlayerSystem;

/// <summary>One search match: display name only, no balances (D-20).</summary>
public sealed record PlayerSummary(PlayerRef Player, string? FirstName, string? LastName)
{
    /// <inheritdoc />
    public override string ToString() => nameof(PlayerSummary);
}
