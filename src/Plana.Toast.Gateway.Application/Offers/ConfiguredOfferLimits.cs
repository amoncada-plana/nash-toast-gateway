using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Players;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Application.Offers;

/// <summary>
/// The limits of D-48 / D-49: the values configured for the property and the player's club rank, and for the daily limit
/// what the player already took from the account this gaming day, read from the player system. The player system's own
/// remaining limit is not used until its meaning is confirmed (O-02). The spending is read only when a daily limit applies.
/// Any value that cannot be read is a failure, so no offer of that kind is made (D-51 (4)).
/// </summary>
public sealed class ConfiguredOfferLimits(IPlayerSystemResolver systems) : IOfferLimitSource
{
    /// <summary>The spending, the account or the points rate needed for a configured limit cannot be read.</summary>
    public static readonly Error Unreadable = new("limits.unreadable", "A configured limit cannot be checked now.");

    /// <inheritdoc />
    public async Task<Result<OfferLimits>> GetAsync(
        IdentifiedPlayer player, PropertySettings property, PlayerAccountKind kind, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(property);

        var snapshot = player.Snapshot;
        var isPoints = kind == PlayerAccountKind.Points;
        var limit = (isPoints ? property.PointsLimits : property.CompsLimits).For(snapshot.RankName);
        if (limit.IsNone)
        {
            return Result<OfferLimits>.Success(OfferLimits.None);
        }

        // Points limits are in points; the offers are in dollars (D-33).
        int? rate = null;
        if (isPoints)
        {
            if (snapshot.PointsPerDollar is not { } pointsPerDollar || !PointsConversion.IsValidRate(pointsPerDollar))
            {
                return Result<OfferLimits>.Failure(Unreadable);
            }

            rate = pointsPerDollar;
        }

        Money? remaining = null;
        if (limit.Daily is { } daily)
        {
            var account = isPoints ? snapshot.Points : snapshot.Comps;
            if (account?.AccountKey is not { } accountKey)
            {
                return Result<OfferLimits>.Failure(Unreadable);
            }

            var spent = await systems.GetLookup(property.PlayerSystem)
                .GetSpentTodayAsync(snapshot.Player, accountKey, property, cancellationToken).ConfigureAwait(false);
            if (spent.IsFailure)
            {
                return Result<OfferLimits>.Failure(Unreadable);
            }

            remaining = ToDollars(Math.Max(0m, daily - spent.Value), rate);
        }

        Money? perTransaction = limit.PerTransaction is { } single ? ToDollars(single, rate) : null;
        return Result<OfferLimits>.Success(new OfferLimits(perTransaction, remaining));
    }

    /// <summary>Dollars of an amount in account units, rounded down: never more than the limit allows.</summary>
    private static Money ToDollars(decimal units, int? pointsPerDollar) =>
        pointsPerDollar is { } rate
            ? PointsConversion.ToDollars(Points.From((long)decimal.Floor(units)), rate)
            : Money.FromDollars(decimal.Floor(units * 100m) / 100m);
}
