using System.Reflection;

using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Loyalty;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Tests.Loyalty;

public sealed class LoyaltyOtherTypesTests
{
    [Theory]
    [InlineData(LoyaltyTransactionType.LoyaltyRedeem)]
    [InlineData(LoyaltyTransactionType.LoyaltyAccrue)]
    [InlineData(LoyaltyTransactionType.LoyaltyReverse)]
    public async Task RedeemAccrueReverse_AreAccepted_WithoutTouchingThePlayerSystem(LoyaltyTransactionType type)
    {
        var kit = new LoyaltyTestKit();

        var first = await kit.SendAsync(type);
        var replay = await kit.SendAsync(type);

        Assert.Equal(LoyaltyTransactionStatus.Accept, first.Value.TransactionStatus);
        Assert.Equal(first.Value, replay.Value);
        Assert.Equal(0, kit.Players.Calls);
    }

    [Fact]
    public async Task Redeem_RejectsRedemptions_SoNoFreeDiscountIsGiven()
    {
        var redemption = new Redemption { Identifier = "x", AppliedDiscountGuid = "d-1", Amount = 5m };

        var result = await new LoyaltyTestKit().SendAsync(LoyaltyTransactionType.LoyaltyRedeem, new LoyaltyTransaction
        {
            CheckTransactionInformation = new TransactionInformationCheck { LoyaltyIdentifier = LoyaltyTestKit.Card, Redemptions = [redemption] },
        });

        Assert.Equal(LoyaltyTransactionStatus.Accept, result.Value.TransactionStatus);
        Assert.Equal(redemption, Assert.Single(result.Value.CheckResponse!.RejectedRedemptions!).Redemption);
    }

    [Fact]
    public async Task Signup_IsDeclined()
    {
        var result = await new LoyaltyTestKit().SendAsync(LoyaltyTransactionType.LoyaltySignup);

        Assert.Equal(new LoyaltyErrorReply(400, LoyaltyTransactionStatus.ErrorAccountInvalid), LoyaltyErrorCatalogue.Map(result.Error));
    }

    [Fact]
    public void UnknownTransactionToReverse_IsTransactionDoesNotExist() =>
        Assert.Equal(
            new LoyaltyErrorReply(400, LoyaltyTransactionStatus.ErrorTransactionDoesNotExist),
            LoyaltyErrorCatalogue.Map(LoyaltyErrors.TransactionNotFound));

    [Fact]
    public async Task Transfer_IsNotSupported()
    {
        var result = await new LoyaltyTestKit().SendAsync(LoyaltyTransactionType.LoyaltyTransfer);

        Assert.Equal(
            new LoyaltyErrorReply(400, LoyaltyTransactionStatus.ErrorInvalidToastTransactionType), LoyaltyErrorCatalogue.Map(result.Error));
    }

    [Fact]
    public async Task Search_WithoutMatch_IsHttp404()
    {
        var result = await new LoyaltyTestKit().SearchAsync("Nobody");

        Assert.Equal(new LoyaltyErrorReply(404, LoyaltyTransactionStatus.ErrorAccountInvalid), LoyaltyErrorCatalogue.Map(result.Error));
    }

    [Fact]
    public async Task Search_WithoutCriteria_IsInvalid() =>
        Assert.Equal(LoyaltyErrors.InvalidRequest, (await new LoyaltyTestKit().SearchAsync(" ")).Error);

    [Fact]
    public void Catalogue_MapsEveryError()
    {
        var errors = new[] { typeof(LoyaltyErrors), typeof(PlayerErrors) }
            .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static))
            .Select(f => (Error)f.GetValue(null)!)
            .ToList();

        // HTTP 500 is reserved for "system unavailable"; anything else landing there was forgotten in the catalogue.
        Assert.Equal([PlayerErrors.SystemUnavailable], errors.Where(e => LoyaltyErrorCatalogue.Map(e).HttpStatus == 500));
        Assert.Equal(new LoyaltyErrorReply(500, null), LoyaltyErrorCatalogue.Map(new Error("something.new", "")));
    }
}
