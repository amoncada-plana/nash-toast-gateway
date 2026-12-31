namespace Plana.Toast.Gateway.Application.Ports.PlayerSystem;

/// <summary>
/// Everything a lookup needs about one player, read together so the adapter can call its system in parallel (O-08).
/// The adapter reports facts; whether the player is accepted is decided by the Application layer.
/// </summary>
public sealed record PlayerSnapshot
{
    /// <summary>The player.</summary>
    public required PlayerRef Player { get; init; }

    /// <summary>Preferred name, or first name when there is none.</summary>
    public string? FirstName { get; init; }

    /// <summary>Last name.</summary>
    public string? LastName { get; init; }

    /// <summary>Club rank name (nConnect <c>PlayerProfile.RankName</c>), for the rank limits (D-49); null when not known.</summary>
    public string? RankName { get; init; }

    /// <summary>The player record is active.</summary>
    public required bool IsActive { get; init; }

    /// <summary>The player has a stop (barred).</summary>
    public required bool IsBarred { get; init; }

    /// <summary>The player's balances must not be shown.</summary>
    public required bool IsPrivate { get; init; }

    /// <summary>The player profile is PIN protected (D-19).</summary>
    public required bool IsPinProtected { get; init; }

    /// <summary>The swiped card. Null when the player was not identified by a swipe.</summary>
    public PlayerCardStatus? Card { get; init; }

    /// <summary>Points account. Null when the player has none.</summary>
    public PlayerAccountBalance? Points { get; init; }

    /// <summary>Comps account. Null when the player has none.</summary>
    public PlayerAccountBalance? Comps { get; init; }

    /// <summary>Promo account (display only, D-11). Null when not configured or the player has none.</summary>
    public PlayerAccountBalance? Promo { get; init; }

    /// <summary>Points per dollar from the player system; null until a valid rate was read (D-33).</summary>
    public int? PointsPerDollar { get; init; }

    /// <inheritdoc />
    public override string ToString() => $"{nameof(PlayerSnapshot)}({Player.PlayerSystem})";
}
