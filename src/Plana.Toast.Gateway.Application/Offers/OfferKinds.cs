using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Application.Offers;

/// <summary>
/// The two offers the gateway makes (D-38). The identifier is fixed per kind so a redemption Toast sends back (T-45, T-46)
/// is matched to its kind; the name is what staff see on the POS.
/// </summary>
public static class OfferKinds
{
    /// <summary>Identifier of the points offer.</summary>
    public const string PointsIdentifier = "PLAYER_POINTS";

    /// <summary>Identifier of the comps offer.</summary>
    public const string CompsIdentifier = "PLAYER_COMPS";

    /// <summary>Both kinds, in the order the offers are listed.</summary>
    public static IReadOnlyList<PlayerAccountKind> All { get; } = [PlayerAccountKind.Comps, PlayerAccountKind.Points];

    /// <summary>The offer identifier of a kind.</summary>
    public static string Identifier(PlayerAccountKind kind) => kind == PlayerAccountKind.Points ? PointsIdentifier : CompsIdentifier;

    /// <summary>The name staff see.</summary>
    public static string Name(PlayerAccountKind kind) => kind == PlayerAccountKind.Points ? "Player points" : "Player comps";

    /// <summary>The kind of a redemption's identifier; null when it is not one of ours.</summary>
    public static PlayerAccountKind? Find(string? identifier) => identifier switch
    {
        PointsIdentifier => PlayerAccountKind.Points,
        CompsIdentifier => PlayerAccountKind.Comps,
        _ => null,
    };

    /// <summary>The other kind.</summary>
    public static PlayerAccountKind Other(PlayerAccountKind kind) =>
        kind == PlayerAccountKind.Points ? PlayerAccountKind.Comps : PlayerAccountKind.Points;
}
