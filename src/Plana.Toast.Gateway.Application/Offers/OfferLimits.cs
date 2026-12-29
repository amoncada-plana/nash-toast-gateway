using Plana.Toast.Gateway.Application.Common;

namespace Plana.Toast.Gateway.Application.Offers;

/// <summary>The limits that cap one kind of offer for a player (D-48, D-49), in dollars. Null = no limit.</summary>
/// <param name="PerTransaction">Most one redemption may take.</param>
/// <param name="RemainingToday">What is left of the daily limit this gaming day.</param>
public sealed record OfferLimits(Money? PerTransaction, Money? RemainingToday)
{
    /// <summary>No limit applies.</summary>
    public static OfferLimits None { get; } = new(null, null);
}
