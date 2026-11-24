using System.Globalization;

namespace Plana.Toast.Gateway.Application.Common;

/// <summary>
/// An OASIS points quantity, held as <see cref="long"/> and never negative (CLAUDE.md).
/// Conversion to dollars uses the property's PointsPerDollar rule (D-33) and lives in the rules engine, not here.
/// </summary>
public readonly record struct Points : IComparable<Points>
{
    private Points(long value)
    {
        Value = value;
    }

    /// <summary>The number of points.</summary>
    public long Value { get; }

    /// <summary>Zero points.</summary>
    public static Points Zero => default;

    /// <summary>Creates a points quantity. Throws when <paramref name="value"/> is negative.</summary>
    public static Points From(long value) =>
        value >= 0
            ? new Points(value)
            : throw new ArgumentOutOfRangeException(nameof(value), value, "Points cannot be negative.");

    public static Points operator +(Points left, Points right) => new(checked(left.Value + right.Value));

    public static bool operator <(Points left, Points right) => left.Value < right.Value;

    public static bool operator >(Points left, Points right) => left.Value > right.Value;

    public static bool operator <=(Points left, Points right) => left.Value <= right.Value;

    public static bool operator >=(Points left, Points right) => left.Value >= right.Value;

    /// <inheritdoc />
    public int CompareTo(Points other) => Value.CompareTo(other.Value);

    /// <inheritdoc />
    public override string ToString() => Value.ToString(CultureInfo.InvariantCulture);
}
