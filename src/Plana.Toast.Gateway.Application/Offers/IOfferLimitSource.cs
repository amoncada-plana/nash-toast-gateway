using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Players;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Application.Offers;

/// <summary>
/// The limits of one kind for a player: from the player system when it provides them, otherwise the gateway's own
/// per-property limits, which work like the OASIS rank limits (D-48, D-49). Built in P1.8.4.
/// </summary>
public interface IOfferLimitSource
{
    /// <summary>
    /// The limits in dollars. A failure means the limit could not be read: no offer of that kind is made, so an unknown
    /// limit is never exceeded.
    /// </summary>
    Task<Result<OfferLimits>> GetAsync(
        IdentifiedPlayer player, PropertySettings property, PlayerAccountKind kind, CancellationToken cancellationToken);
}
