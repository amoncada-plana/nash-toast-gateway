using System.Text.Json.Nodes;

using Plana.Toast.Gateway.Adapters.NConnect.Auth;
using Plana.Toast.Gateway.Adapters.NConnect.Tests.Players;
using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

using WireMock.ResponseBuilders;

namespace Plana.Toast.Gateway.Adapters.NConnect.Tests.Postings;

public sealed class NConnectValuePostingTests : IDisposable
{
    private const string Key = "D0000000000000000A1";

    private static readonly PropertySettings Property = new()
    {
        Id = "nash",
        PlayerSystem = "NCONNECT",
        KeyedAccountNumberAllowed = false,
        PointsAccountType = "1",
        CompsAccountType = "2",
        DebitTransactionType = "5",
        PointsEligibleTag = "Points eligible",
        CompsEligibleTag = "Comp eligible",
        BalanceDisplayTemplate = "{Comp}",
    };

    private static readonly PlayerRef Player = new("NCONNECT", NConnectSimulator.PlayerId);

    private readonly NConnectSimulator _simulator = new(postingTimeout: TimeSpan.FromMilliseconds(300));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static PostingRequest Comps(decimal dollars) => new()
    {
        Player = Player,
        AccountKey = "17",
        IdempotencyKey = Key,
        Amount = PostingAmount.Of(Money.FromDollars(dollars)),
        Comment = "Toast check 1042",
    };

    private Task<Result<Posting>> DebitAsync(PostingRequest? request = null) =>
        _simulator.Postings.DebitAsync(request ?? Comps(12.34m), Property, Token);

    [Fact]
    public async Task Comps_SendsTheVerifiedBody_ToTheIdempotentRoute()
    {
        _simulator.WithOasisPostings();

        var posted = await DebitAsync();

        Assert.Equal("278705", posted.Value.TransactionId);
        var body = JsonNode.Parse(Assert.Single(_simulator.PostedBodies))!.AsObject();
        Assert.Equal(
            """{"AccountId":"17","AccountType":"2","TransactionType":"5","ExternalTransactionId":"D0000000000000000A1","Amount":12.34,"Comment":"Toast check 1042"}""",
            body.ToJsonString());
        Assert.EndsWith(
            $"{NConnectSimulator.BasePath}PlayerInfo/{NConnectSimulator.PlayerId}/Transactions?isidempotent=true",
            Assert.Single(_simulator.RequestedUrls),
            StringComparison.Ordinal);
        Assert.All(_simulator.AuthorizationHeaders, h => Assert.Equal("Bearer test-token", h));
    }

    [Fact]
    public async Task Points_AreSentAsWholePoints_OnThePointsAccount()
    {
        _simulator.WithOasisPostings();

        await DebitAsync(Comps(1m) with { AccountKey = "16", Amount = PostingAmount.Of(Points.From(2_500)) });

        var body = JsonNode.Parse(Assert.Single(_simulator.PostedBodies))!;
        Assert.Equal(("16", "1", "2500"), ((string)body["AccountId"]!, (string)body["AccountType"]!, body["Amount"]!.ToJsonString()));
    }

    [Theory]
    [InlineData(0.01)]
    [InlineData(0.10)]
    [InlineData(99999.99)]
    public async Task Cents_AreSentExactly(decimal dollars)
    {
        _simulator.WithOasisPostings();

        await DebitAsync(Comps(dollars));

        Assert.Equal(dollars, JsonNode.Parse(Assert.Single(_simulator.PostedBodies))!["Amount"]!.GetValue<decimal>());
    }

    [Fact]
    public async Task Timeout_IsUnknown_AndThePostingIsSentOnlyOnce()
    {
        // Posting timeout is 300 ms. WireMock logs a request once its delayed answer is written, so wait past the delay.
        _simulator.Post(NConnectSimulator.Text(201, "https://h/x/transactions/1").WithDelay(TimeSpan.FromMilliseconds(800)));

        var result = await DebitAsync();

        Assert.Equal(PostingErrors.OutcomeUnknown, result.Error);
        await Task.Delay(TimeSpan.FromMilliseconds(1500), Token);
        Assert.Single(_simulator.PostedBodies);
    }

    [Theory]
    [InlineData(500)]
    [InlineData(503)]
    [InlineData(401)]
    public async Task ServerErrorOrUndocumentedAnswer_IsUnknown_AndNotResent(int status)
    {
        _simulator.Post(NConnectSimulator.Text(status));

        var result = await DebitAsync();

        Assert.Equal(PostingErrors.OutcomeUnknown, result.Error);
        Assert.Single(_simulator.PostedBodies);
    }

    [Fact]
    public async Task BusinessRefusal_IsRefused()
    {
        _simulator.Post(NConnectSimulator.ErrorBody(400, "E10201"));

        Assert.Equal(PostingErrors.Refused, (await DebitAsync()).Error);
    }

    [Fact]
    public async Task Answer400WithoutErrorCode_IsUnknown()
    {
        _simulator.Post(Response.Create().WithStatusCode(400).WithHeader("Content-Type", "text/html").WithBody("<html/>"));

        Assert.Equal(PostingErrors.OutcomeUnknown, (await DebitAsync()).Error);
    }

    [Fact]
    public async Task PostedWithoutLocation_IsUnknown_SoTheLookupFindsIt()
    {
        _simulator.Post(NConnectSimulator.Text(201));

        Assert.Equal(PostingErrors.OutcomeUnknown, (await DebitAsync()).Error);
    }

    [Fact]
    public async Task Duplicate_ReturnsTheOriginalTransactionId()
    {
        _simulator.Post(NConnectSimulator.Text(200, "https://h/ati.nconnectoasis/api/v1/playerinfo/x/transactions/278705"));

        var result = await DebitAsync();

        Assert.Equal(new Posting("278705", IsDuplicate: true), result.Value);
    }

    [Fact]
    public async Task NoToken_IsNotSent()
    {
        _simulator.Service<NConnectTokenCache>().Set(new NConnectAccessToken("old", NConnectSimulator.Now.AddHours(-1)));

        Assert.Equal(PostingErrors.NotSent, (await DebitAsync()).Error);
        Assert.Empty(_simulator.PostedBodies);
    }

    [Fact]
    public async Task Lookup_SendsTheVerifiedRoute()
    {
        _simulator.WithOasisPostings();
        await DebitAsync();

        var found = await _simulator.Postings.FindPostingAsync(PostingReference.For(Comps(12.34m)), Property, Token);

        Assert.Equal("278705", found.Value.Posting?.TransactionId);
        Assert.EndsWith(
            $"PlayerInfo/{NConnectSimulator.PlayerId}/Accounts/17/Transactions/ExternalTransactions/{Key}",
            _simulator.RequestedUrls[^1],
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Lookup_UnexpectedEmptyList_StaysUnknown()
    {
        _simulator.Json($"PlayerInfo/{NConnectSimulator.PlayerId}/Accounts/17/Transactions/ExternalTransactions/{Key}", new JsonArray());

        var found = await _simulator.Postings.FindPostingAsync(PostingReference.For(Comps(1m)), Property, Token);

        Assert.Equal(PlayerErrors.SystemUnavailable, found.Error);
    }

    [Fact]
    public async Task KeyLongerThan20_OrForeignPlayer_IsAProgrammingError()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => DebitAsync(Comps(1m) with { IdempotencyKey = new string('D', 21) }));
        await Assert.ThrowsAsync<ArgumentException>(() => DebitAsync(Comps(1m) with { Player = new PlayerRef("FAKE", "1") }));
        Assert.Empty(_simulator.PostedBodies);
    }

    [Fact]
    public async Task Logs_NeverContainThePlayerOrTheAccount()
    {
        _simulator.Post(NConnectSimulator.ErrorBody(400, "E10201"));

        await DebitAsync();

        var logs = _simulator.Logs.Text;
        Assert.Contains("E10201", logs, StringComparison.Ordinal);
        Assert.DoesNotContain(NConnectSimulator.PlayerId, logs, StringComparison.Ordinal);
        Assert.DoesNotContain("Toast check", logs, StringComparison.Ordinal);
    }

    public void Dispose() => _simulator.Dispose();
}
