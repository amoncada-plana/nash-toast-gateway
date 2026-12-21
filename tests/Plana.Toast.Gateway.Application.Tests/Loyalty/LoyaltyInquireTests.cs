using Plana.Toast.Gateway.Application.Loyalty;
using Plana.Toast.Gateway.Application.Players;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;
using Plana.Toast.Gateway.Tests.Shared;

namespace Plana.Toast.Gateway.Application.Tests.Loyalty;

public sealed class LoyaltyInquireTests
{
    private const string PrintedNumber = "5550001";

    [Fact]
    public async Task Swipe_ReturnsNameBalancesAndNoOffers()
    {
        var result = await new LoyaltyTestKit().InquireAsync(LoyaltyTestKit.Card);

        Assert.Equal(LoyaltyTransactionStatus.Accept, result.Value.TransactionStatus);
        var check = result.Value.CheckResponse!;
        Assert.Equal("Pat", check.AccountInfo?.FirstName);
        Assert.Equal("12,500", check.AccountInfo?.PointsBalance);
        Assert.Equal("Comp $45.00 · Points 12,500 (≈ $125.00)", check.UserMessage);
        Assert.Empty(check.Offers!);
        Assert.Equal(0, check.RedemptionLimit?.MaxRedemptions);
        Assert.Null(check.RejectedRedemptions);
    }

    [Fact]
    public async Task Token_IdentifiesTheSamePlayerAgain_WithFreshBalances()
    {
        var kit = new LoyaltyTestKit();
        var token = (await kit.InquireAsync(LoyaltyTestKit.Card)).Value.CheckResponse!.AccountInfo!.Identifier;
        kit.Players.Add(LoyaltyTestKit.Card, InMemoryPlayerLookup.Player() with { Points = new PlayerAccountBalance(100m, false, false) });

        var again = await kit.InquireAsync(token);

        Assert.Equal(token, again.Value.CheckResponse!.AccountInfo!.Identifier);
        Assert.Equal("100", again.Value.CheckResponse.AccountInfo.PointsBalance); // D-41: read again, not replayed
    }

    [Fact]
    public async Task TokenOfAnotherProperty_IsRejected()
    {
        var kit = new LoyaltyTestKit();
        var token = (await kit.InquireAsync(LoyaltyTestKit.Card)).Value.CheckResponse!.AccountInfo!.Identifier;
        kit.Property = kit.Property with { Id = "other" };

        Assert.Equal(PlayerErrors.InvalidIdentifier, (await kit.InquireAsync(token)).Error);
    }

    [Fact]
    public async Task KeyedNumber_WorksOnlyWhereAllowed()
    {
        var kit = new LoyaltyTestKit();
        Assert.Equal(PlayerErrors.NotFound, (await kit.InquireAsync(PrintedNumber)).Error);

        kit.Property = kit.Property with { KeyedAccountNumberAllowed = true };
        var allowed = await kit.InquireAsync(PrintedNumber);

        Assert.Equal("12,500", allowed.Value.CheckResponse?.AccountInfo?.PointsBalance);
    }

    [Fact]
    public async Task PlayerFoundBySearch_NeverShowsBalances()
    {
        var kit = new LoyaltyTestKit();
        var account = Assert.Single((await kit.SearchAsync("Samplesurname")).Value.SearchResponse!.Accounts!);
        Assert.Null(account.PointsBalance);

        var check = (await kit.InquireAsync(account.Identifier)).Value.CheckResponse!;

        Assert.Equal("Pat", check.AccountInfo?.FirstName);
        Assert.Null(check.AccountInfo?.PointsBalance);
        Assert.Null(check.UserMessage);
    }

    [Fact]
    public async Task PrivatePlayer_IsIdentifiedWithoutBalances()
    {
        var check = (await new LoyaltyTestKit(InMemoryPlayerLookup.Player() with { IsPrivate = true })
            .InquireAsync(LoyaltyTestKit.Card)).Value.CheckResponse!;

        Assert.Equal("Pat", check.AccountInfo?.FirstName);
        Assert.Null(check.AccountInfo?.PointsBalance);
        Assert.Null(check.UserMessage);
    }

    [Fact]
    public async Task RejectedPlayer_GetsNoData() =>
        Assert.Equal(
            PlayerErrors.Barred,
            (await new LoyaltyTestKit(InMemoryPlayerLookup.Player() with { IsBarred = true }).InquireAsync(LoyaltyTestKit.Card)).Error);

    [Theory]
    [InlineData("%B123456789012345678^SAMPLE^?")] // raw track: not guessed at (O-15)
    [InlineData(";123456789012345678?")]
    [InlineData("12 34")]
    [InlineData("pt.garbage")]
    public async Task UnsupportedIdentifier_IsRejectedWithoutALookup(string identifier)
    {
        var kit = new LoyaltyTestKit();

        Assert.Equal(PlayerErrors.InvalidIdentifier, (await kit.InquireAsync(identifier)).Error);
        Assert.Equal(0, kit.Players.Calls);
    }

    [Fact]
    public async Task MissingIdentifier_IsInvalid() =>
        Assert.Equal(LoyaltyErrors.InvalidRequest, (await new LoyaltyTestKit().InquireAsync(null)).Error);

    [Fact]
    public async Task SystemDown_IsReported()
    {
        var kit = new LoyaltyTestKit();
        kit.Players.IsDown = true;

        Assert.Equal(PlayerErrors.SystemUnavailable, (await kit.InquireAsync(LoyaltyTestKit.Card)).Error);
    }

    [Fact]
    public async Task SubmittedRedemptions_AreRejected()
    {
        var redemption = new Redemption { Identifier = "x", AppliedDiscountGuid = "d-1" };

        var check = (await new LoyaltyTestKit().InquireAsync(LoyaltyTestKit.Card, redemption)).Value.CheckResponse!;

        Assert.Equal(redemption, Assert.Single(check.RejectedRedemptions!).Redemption);
        Assert.Null(check.AppliedRedemptions);
    }

    [Fact]
    public async Task ProviderDecides_WhichSubmittedRedemptionsStayApplied()
    {
        var valid = new Redemption { Identifier = "points", AppliedDiscountGuid = "d-1", Amount = 10m };
        var stale = new Redemption { Identifier = "comps", AppliedDiscountGuid = "d-2", Amount = 5m };
        var provider = new StubOffers(new LoyaltyOffers(
            [new Offer { Identifier = "points", Amount = 10m }], 2, [valid], [new RejectedRedemption { Redemption = stale }]));

        var check = (await new LoyaltyTestKit(offers: provider).InquireAsync(LoyaltyTestKit.Card, valid, stale)).Value.CheckResponse!;

        Assert.Equal(valid, Assert.Single(check.AppliedRedemptions!));
        Assert.Equal(stale, Assert.Single(check.RejectedRedemptions!).Redemption);
        Assert.Equal(2, check.RedemptionLimit?.MaxRedemptions);
        Assert.Equal(LoyaltyTestKit.TransactionGuid, provider.Request?.TransactionGuid);
    }

    private sealed class StubOffers(LoyaltyOffers offers) : ILoyaltyOfferProvider
    {
        public LoyaltyRequest? Request { get; private set; }

        public Task<LoyaltyOffers> GetOffersAsync(IdentifiedPlayer player, LoyaltyRequest request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(offers);
        }
    }
}
