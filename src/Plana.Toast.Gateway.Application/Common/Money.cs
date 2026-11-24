using System.Globalization;

namespace Plana.Toast.Gateway.Application.Common;

/// <summary>
/// A dollar amount held as <see cref="decimal"/> and always rounded half-even (banker's rounding) to cents,
/// as Toast does (CLAUDE.md). No implicit conversions: read <see cref="Amount"/> explicitly.
/// </summary>
public readonly record struct Money : IComparable<Money>
{
    private Money(decimal amount)
    {
        Amount = amount;
    }

    /// <summary>The amount in dollars, at most two decimal places.</summary>
    public decimal Amount { get; }

    /// <summary>$0.00.</summary>
    public static Money Zero => default;

    /// <summary>Creates an amount, rounding half-even to cents (e.g. 1.005 → 1.00, 1.015 → 1.02).</summary>
    public static Money FromDollars(decimal dollars) =>
        new(decimal.Round(dollars, 2, MidpointRounding.ToEven));

    public static Money operator +(Money left, Money right) => new(left.Amount + right.Amount);

    public static Money operator -(Money left, Money right) => new(left.Amount - right.Amount);

    public static bool operator <(Money left, Money right) => left.Amount < right.Amount;

    public static bool operator >(Money left, Money right) => left.Amount > right.Amount;

    public static bool operator <=(Money left, Money right) => left.Amount <= right.Amount;

    public static bool operator >=(Money left, Money right) => left.Amount >= right.Amount;

    /// <inheritdoc />
    public int CompareTo(Money other) => Amount.CompareTo(other.Amount);

    /// <summary>Invariant two-decimal text, e.g. <c>12.30</c>.</summary>
    public override string ToString() => Amount.ToString("0.00", CultureInfo.InvariantCulture);
}
