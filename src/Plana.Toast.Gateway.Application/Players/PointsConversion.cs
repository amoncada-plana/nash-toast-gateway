using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Application.Players;

/// <summary>Points ↔ dollars (D-33). Staff never see more than the player can spend, so everything rounds down.</summary>
public static class PointsConversion
{
    /// <summary>Only a positive multiple of 100 is accepted, so one cent is always a whole number of points.</summary>
    public static bool IsValidRate(int pointsPerDollar) => pointsPerDollar > 0 && pointsPerDollar % 100 == 0;

    /// <summary>Dollar value of points, rounded down to the cent.</summary>
    public static Money ToDollars(Points points, int pointsPerDollar)
    {
        if (!IsValidRate(pointsPerDollar))
        {
            throw new ArgumentOutOfRangeException(nameof(pointsPerDollar), pointsPerDollar, "Must be a positive multiple of 100.");
        }

        var cents = points.Value / (pointsPerDollar / 100);
        return Money.FromDollars(cents / 100m);
    }

    /// <summary>Points to post for a dollar amount: exact, since one cent is a whole number of points (D-33).</summary>
    public static Points ToPoints(Money dollars, int pointsPerDollar)
    {
        if (!IsValidRate(pointsPerDollar))
        {
            throw new ArgumentOutOfRangeException(nameof(pointsPerDollar), pointsPerDollar, "Must be a positive multiple of 100.");
        }

        if (dollars < Money.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(dollars), "Must not be negative.");
        }

        return Points.From(checked((long)(dollars.Amount * 100m) * (pointsPerDollar / 100)));
    }

    /// <summary>Whole points available; a missing or negative balance is zero.</summary>
    public static Points Spendable(PlayerAccountBalance? account) =>
        account is { Balance: > 0 } ? Points.From((long)decimal.Floor(account.Balance)) : Points.Zero;

    /// <summary>Dollars available, rounded down to the cent; a missing or negative balance is zero.</summary>
    public static Money SpendableDollars(PlayerAccountBalance? account) =>
        account is { Balance: > 0 } ? Money.FromDollars(decimal.Floor(account.Balance * 100m) / 100m) : Money.Zero;
}
