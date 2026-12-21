using Plana.Toast.Gateway.Application.Common;

namespace Plana.Toast.Gateway.Application.Ports.PlayerSystem;

/// <summary>Expected lookup failures (D-18 §6). Messages are for logs and contain no player data.</summary>
public static class PlayerErrors
{
    public static readonly Error NotFound = new("player.not_found", "No player matches the identifier.");
    public static readonly Error Ambiguous = new("player.ambiguous", "More than one player matches the identifier.");
    public static readonly Error TooManyMatches = new("player.too_many_matches", "The search matches too many players.");
    public static readonly Error Barred = new("player.barred", "The player has a stop.");
    public static readonly Error Inactive = new("player.inactive", "The player is inactive.");
    public static readonly Error PinProtected = new("player.pin_protected", "PIN-protected account – please see the Players Club.");
    public static readonly Error CardLost = new("card.lost", "The card is reported lost.");
    public static readonly Error CardInactive = new("card.inactive", "The card is inactive.");
    public static readonly Error CardExpired = new("card.expired", "The card is expired.");
    public static readonly Error AccountFrozen = new("account.frozen", "A points or comps account is frozen.");
    public static readonly Error InvalidIdentifier = new("identifier.invalid", "The identifier has an unsupported format or an invalid token.");
    public static readonly Error SystemUnavailable = new("system.unavailable", "Players Club system unavailable.");
}
