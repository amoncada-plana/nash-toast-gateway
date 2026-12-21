using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Application.Players;

/// <summary>Player checks of UC-01. DAP / Self / Casino exclusions are not checked for F&amp;B (D-09).</summary>
public static class PlayerValidator
{
    /// <summary>The first reason to reject the player, or null when the player is accepted.</summary>
    public static Error? FindRejection(PlayerSnapshot player)
    {
        ArgumentNullException.ThrowIfNull(player);

        return player switch
        {
            { IsBarred: true } => PlayerErrors.Barred,
            { IsActive: false } => PlayerErrors.Inactive,
            { Card.IsLost: true } => PlayerErrors.CardLost,
            { Card.IsActive: false } => PlayerErrors.CardInactive,
            { Card.IsExpired: true } => PlayerErrors.CardExpired,
            { IsPinProtected: true } or { Card.IsPinProtected: true }
                or { Points.IsPinProtected: true } or { Comps.IsPinProtected: true } => PlayerErrors.PinProtected,
            { Points.IsFrozen: true } or { Comps.IsFrozen: true } => PlayerErrors.AccountFrozen,
            _ => null,
        };
    }
}
