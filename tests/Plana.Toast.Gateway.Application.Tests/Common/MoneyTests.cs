using System.Globalization;

using Plana.Toast.Gateway.Application.Common;

namespace Plana.Toast.Gateway.Application.Tests.Common;

public sealed class MoneyTests
{
    [Theory]
    [InlineData("1.005", "1.00")]
    [InlineData("1.015", "1.02")]
    [InlineData("2.675", "2.68")]
    [InlineData("2.665", "2.66")]
    [InlineData("-1.005", "-1.00")]
    [InlineData("-1.015", "-1.02")]
    [InlineData("10", "10.00")]
    [InlineData("0.004", "0.00")]
    [InlineData("0.006", "0.01")]
    public void FromDollars_RoundsHalfEvenToCents(string input, string expected)
    {
        var money = Money.FromDollars(decimal.Parse(input, CultureInfo.InvariantCulture));

        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), money.Amount);
        Assert.Equal(expected, money.ToString());
    }

    [Fact]
    public void Zero_IsDefault()
    {
        Assert.Equal(0m, Money.Zero.Amount);
        Assert.Equal(default, Money.Zero);
    }

    [Fact]
    public void Equality_IgnoresDecimalScale()
    {
        Assert.Equal(Money.FromDollars(1.5m), Money.FromDollars(1.50m));
    }

    [Fact]
    public void Arithmetic_And_Comparison_Work()
    {
        var a = Money.FromDollars(10.25m);
        var b = Money.FromDollars(0.75m);

        Assert.Equal(Money.FromDollars(11.00m), a + b);
        Assert.Equal(Money.FromDollars(9.50m), a - b);
        Assert.True(a > b);
        Assert.True(b < a);
        Assert.True(a >= Money.FromDollars(10.25m));
        Assert.True(b <= Money.FromDollars(0.75m));
        Assert.Equal(1, a.CompareTo(b));
    }
}
