using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Players;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Application.Offers;

/// <summary>
/// Stands in until the limit source of D-48 / D-49 is built (P1.8.6): every limit is unreadable, so no points or comps offer
/// is made (D-51 (4)) and LOYALTY_REDEEM rejects every redemption. Never an offer without its limit.
/// </summary>
public sealed class UnreadableOfferLimits : IOfferLimitSource
{
    /// <summary>The failure returned for every player and kind.</summary>
    public static readonly Error NotBuilt = new("limits.not_built", "The offer limits are not available yet.");

    /// <inheritdoc />
    public Task<Result<OfferLimits>> GetAsync(
        IdentifiedPlayer player, PropertySettings property, PlayerAccountKind kind, CancellationToken cancellationToken) =>
        Task.FromResult(Result<OfferLimits>.Failure(NotBuilt));
}
