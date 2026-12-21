namespace Plana.Toast.Gateway.Application.Ports.PlayerSystem;

/// <summary>A player in one player system (D-18). <see cref="ToString"/> never reveals the player key.</summary>
/// <param name="PlayerSystem">System key, e.g. <c>NCONNECT</c>.</param>
/// <param name="PlayerKey">The system's own player key (nConnect: PlayerID). Never log or return it.</param>
public sealed record PlayerRef(string PlayerSystem, string PlayerKey)
{
    /// <inheritdoc />
    public override string ToString() => $"{nameof(PlayerRef)}({PlayerSystem})";
}
