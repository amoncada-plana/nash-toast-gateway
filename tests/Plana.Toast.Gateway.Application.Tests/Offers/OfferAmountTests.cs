using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Offers;
using Plana.Toast.Gateway.Application.Players;

namespace Plana.Toast.Gateway.Application.Tests.Offers;

public sealed class OfferAmountTests
{
    private static Money D(decimal dollars) => Money.FromDollars(dollars);

    [Theory]
    [InlineData(50, 100, 50)]   // eligible is the lowest
    [InlineData(50, 30, 30)]    // balance is the lowest (D-36)
    [InlineData(50, 0, 0)]      // no balance: no offer
    [InlineData(0, 100, 0)]     // nothing eligible: no offer
    public void LowestOfEligibleAndBalance(decimal eligible, decimal available, decimal expected) =>
        Assert.Equal(D(expected), OfferAmount.Calculate(D(eligible), D(available)));

    [Fact]
    public void OtherOfferAlreadyApplied_ReducesThisOne()
    {
        // UC-03 example: $100 check, $25 comps applied, points can cover at most $75.
        Assert.Equal(D(75m), OfferAmount.Calculate(D(100m), D(500m), otherOffer: D(25m)));
    }

    [Fact]
    public void OtherOfferCoveringEverything_LeavesNothing() =>
        Assert.Equal(Money.Zero, OfferAmount.Calculate(D(50m), D(500m), otherOffer: D(60m)));

    [Fact]
    public void DailyLimitLeft_CapsTheOffer() =>
        Assert.Equal(D(12m), OfferAmount.Calculate(D(50m), D(500m), remainingDailyLimit: D(12m)));

    [Fact]
    public void DailyLimitUsedUp_GivesNoOffer() =>
        Assert.Equal(Money.Zero, OfferAmount.Calculate(D(50m), D(500m), remainingDailyLimit: Money.Zero));

    [Fact]
    public void PerTransactionLimit_CapsTheOffer() =>
        Assert.Equal(D(20m), OfferAmount.Calculate(D(50m), D(500m), remainingDailyLimit: D(40m), perTransactionLimit: D(20m)));

    [Fact]
    public void NegativeBalance_GivesNoOffer() =>
        Assert.Equal(Money.Zero, OfferAmount.Calculate(D(50m), D(-1m)));

    [Theory]
    [InlineData(12.34, 100, 1_234)]
    [InlineData(0.01, 100, 1)]
    [InlineData(25.00, 200, 5_000)]
    public void DollarsToPoints_IsExact(decimal dollars, int rate, long points) =>
        Assert.Equal(points, PointsConversion.ToPoints(D(dollars), rate).Value);

    [Fact]
    public void PointsOffer_RoundTrips_WithoutGivingMoreThanTheBalance()
    {
        // 12,345 points at 100:1 = $123.45; posting $123.45 takes exactly 12,345 points.
        var available = PointsConversion.ToDollars(Points.From(12_345), 100);
        var offer = OfferAmount.Calculate(D(200m), available);

        Assert.Equal(12_345, PointsConversion.ToPoints(offer, 100).Value);
    }

    [Fact]
    public void DollarsToPoints_RefusesABadRateOrNegativeAmount()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PointsConversion.ToPoints(D(1m), 150));
        Assert.Throws<ArgumentOutOfRangeException>(() => PointsConversion.ToPoints(D(-1m), 100));
    }
}
