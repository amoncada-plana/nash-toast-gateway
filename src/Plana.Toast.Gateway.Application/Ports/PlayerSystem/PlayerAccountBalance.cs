namespace Plana.Toast.Gateway.Application.Ports.PlayerSystem;

/// <summary>Balance of one account: points for the points account, dollars for comps and promo. May be negative.</summary>
public sealed record PlayerAccountBalance(decimal Balance, bool IsFrozen, bool IsPinProtected)
{
    /// <inheritdoc />
    public override string ToString() => nameof(PlayerAccountBalance);
}
