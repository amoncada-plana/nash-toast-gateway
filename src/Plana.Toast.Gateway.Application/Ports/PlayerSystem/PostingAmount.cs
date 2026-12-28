using Plana.Toast.Gateway.Application.Common;

namespace Plana.Toast.Gateway.Application.Ports.PlayerSystem;

/// <summary>
/// Amount of a posting in the units of its account: whole points, or dollars rounded to cents. Always positive; the
/// transaction type says whether it is taken or added (O-13).
/// </summary>
public readonly record struct PostingAmount
{
    private PostingAmount(PlayerAccountKind account, decimal units)
    {
        if (units <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(units), "A posting amount must be positive.");
        }

        Account = account;
        Units = units;
    }

    /// <summary>The account the amount belongs to.</summary>
    public PlayerAccountKind Account { get; }

    /// <summary>Points, or dollars with at most two decimals.</summary>
    public decimal Units { get; }

    /// <summary>A points amount. Throws when it is zero.</summary>
    public static PostingAmount Of(Points points) => new(PlayerAccountKind.Points, points.Value);

    /// <summary>A comps amount. Throws when it is zero or negative.</summary>
    public static PostingAmount Of(Money dollars) => new(PlayerAccountKind.Comps, dollars.Amount);
}
