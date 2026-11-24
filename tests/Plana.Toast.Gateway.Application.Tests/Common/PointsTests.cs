using Plana.Toast.Gateway.Application.Common;

namespace Plana.Toast.Gateway.Application.Tests.Common;

public sealed class PointsTests
{
    [Theory]
    [InlineData(0L)]
    [InlineData(1L)]
    [InlineData(long.MaxValue)]
    public void From_AcceptsNonNegative(long value)
    {
        Assert.Equal(value, Points.From(value).Value);
    }

    [Theory]
    [InlineData(-1L)]
    [InlineData(long.MinValue)]
    public void From_RejectsNegative(long value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Points.From(value));
    }

    [Fact]
    public void Addition_ThrowsOnOverflow()
    {
        Assert.Throws<OverflowException>(() => Points.From(long.MaxValue) + Points.From(1));
    }

    [Fact]
    public void Addition_And_Comparison_Work()
    {
        var a = Points.From(500);
        var b = Points.From(250);

        Assert.Equal(Points.From(750), a + b);
        Assert.True(a > b);
        Assert.True(b < a);
        Assert.Equal(default, Points.Zero);
        Assert.Equal("500", a.ToString());
    }
}
