using System.Text.Json.Nodes;

using Plana.Toast.Gateway.Adapters.NConnect.Auth;
using Plana.Toast.Gateway.Adapters.NConnect.Players;
using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

using WireMock.ResponseBuilders;

namespace Plana.Toast.Gateway.Adapters.NConnect.Tests.Players;

public sealed class NConnectPlayerLookupTests : IDisposable
{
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
        PromoAccountType = "4",
        BalanceDisplayTemplate = "{Comp}",
    };

    private readonly NConnectSimulator _simulator = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task<Result<PlayerSnapshot>> SwipeAsync() => _simulator.Lookup.FindByCardAsync(NConnectSimulator.Card, Property, Token);

    [Fact]
    public async Task Swipe_SendsTheVerifiedRequests_AndMapsThePlayer()
    {
        _simulator.WithPlayer();

        var player = (await SwipeAsync()).Value;

        Assert.Equal(("Pat", "Samplesurname"), (player.FirstName, player.LastName));
        Assert.Equal(5m, player.Promo?.Balance);
        Assert.Equal(100, player.PointsPerDollar);
        Assert.Equal("Evergreen", player.RankName);
        Assert.False(player.IsPrivate);
        Assert.False(player.IsPinProtected);

        var urls = _simulator.RequestedUrls.Select(u => Uri.UnescapeDataString(new Uri(u).PathAndQuery)[NConnectSimulator.BasePath.Length..]);
        Assert.Equal(
            new[]
            {
                $"PlayerInfo?$search=CardSwipe={NConnectSimulator.Card}",
                $"PlayerInfo/{NConnectSimulator.PlayerId}/Card",
                $"PlayerInfo/{NConnectSimulator.PlayerId}/PlayerStop",
                $"PlayerInfo/{NConnectSimulator.PlayerId}?$select=accounts",
            }.Order(StringComparer.Ordinal),
            urls.Order(StringComparer.Ordinal));
        Assert.All(_simulator.AuthorizationHeaders, h => Assert.Equal("Bearer test-token", h));
    }

    [Fact]
    public async Task Search_CombinesCriteria_WithVerifiedFieldNamesOnly()
    {
        _simulator.Json("PlayerInfo", NConnectSimulator.Page(2));

        var result = await _simulator.Lookup.SearchAsync(
            new PlayerSearchCriteria("Pat", "O'Neil & Co", "6035550100", "pat+x@example.test"), Property, Token);

        Assert.Equal(2, result.Value.Count);
        Assert.EndsWith(
            "?$search=FirstName=Pat,LastName=O'Neil & Co,Phone=6035550100,Email=pat+x@example.test",
            Uri.UnescapeDataString(Assert.Single(_simulator.RequestedUrls)),
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("a,CardSwipe=1")]
    [InlineData("a=b")]
    public async Task Search_NeverSendsAValueThatCouldAddASearchField(string lastName)
    {
        var result = await _simulator.Lookup.SearchAsync(new PlayerSearchCriteria(null, lastName, null, null), Property, Token);

        Assert.True(result.IsFailure);
        Assert.Empty(_simulator.RequestedUrls);
    }

    [Fact]
    public async Task TooManyMatches_AreRefused()
    {
        // nConnect ignores a search it does not understand and returns every player (O-38).
        _simulator.Search($"CardSwipe={NConnectSimulator.Card}", NConnectSimulator.Page(2));
        _simulator.Search("LastName=Sample", NConnectSimulator.Page(NConnectPlayerLookup.MaxSearchMatches + 1));

        Assert.Equal(PlayerErrors.Ambiguous, (await SwipeAsync()).Error);
        Assert.Equal(
            PlayerErrors.TooManyMatches,
            (await _simulator.Lookup.SearchAsync(new PlayerSearchCriteria(null, "Sample", null, null), Property, Token)).Error);
    }

    [Fact]
    public async Task AbsentBooleans_AreFalse_SoActiveFlagsBlock()
    {
        // D-37
        var player = NConnectSimulator.Player();
        player["PlayerProfile"]!.AsObject().Remove("PlayerActive");
        var card = NConnectSimulator.CardRecord();
        card.Remove("IdActive");
        _simulator.WithPlayer(player, card);

        var result = (await SwipeAsync()).Value;

        Assert.False(result.IsActive);
        Assert.False(result.Card!.IsActive);
        Assert.False(result.Card.IsLost);
    }

    [Fact]
    public async Task Flags_AreMapped()
    {
        var player = NConnectSimulator.Player();
        player["PlayerProfile"]!["PlayerPrivacy"] = true;
        player["PlayerProfile"]!["PinProtected"] = true;
        player["PlayerAccountBalance"]!["PlayerAccount"]![0]!["PinProtected"] = true;
        player["PlayerAccountBalance"]!["PlayerBalance"]![0]!["AccountFrozen"] = true;
        player["PlayerAccountBalance"]!["PlayerBalance"]![1]!["AccountFrozenDate"] = "2026-12-01T00:00:00";
        var card = NConnectSimulator.CardRecord();
        card["IdLost"] = true;
        card["PinProtected"] = true;
        _simulator.WithPlayer(player, card);
        _simulator.Json($"PlayerInfo/{NConnectSimulator.PlayerId}/PlayerStop", new JsonArray(new JsonObject { ["StopType"] = "1" }), 200);

        var result = (await SwipeAsync()).Value;

        Assert.True(result.IsPrivate);
        Assert.True(result.IsPinProtected);
        Assert.True(result.Points!.IsPinProtected);
        Assert.True(result.Points.IsFrozen);
        Assert.True(result.Comps!.IsFrozen);
        Assert.True(result.Card!.IsLost);
        Assert.True(result.Card.IsPinProtected);
    }

    [Fact]
    public async Task AnyStop_BarsThePlayer()
    {
        _simulator.WithPlayer();
        _simulator.Respond(
            $"PlayerInfo/{NConnectSimulator.PlayerId}/PlayerStop",
            Response.Create().WithHeader("Content-Type", "application/json").WithBody("""[{"StopType":"1","StopActive":true}]"""),
            priority: 1);

        Assert.True((await SwipeAsync()).Value.IsBarred);
    }

    // 15 Dec 2026, noon in the nConnect server zone.
    [Theory]
    [InlineData("2026-12-14T00:00:00", true)]
    [InlineData("2026-12-15T00:00:00", false)]
    [InlineData("2026-12-16T00:00:00", false)]
    public async Task CardExpiry_UsesTheServerZone(string expiry, bool expired)
    {
        var card = NConnectSimulator.CardRecord();
        card["IdExpiry"] = expiry;
        _simulator.WithPlayer(card: card);

        Assert.Equal(expired, (await SwipeAsync()).Value.Card!.IsExpired);
    }

    [Fact]
    public async Task CardExpiry_CannotBeCheckedWithoutTheZone_SoTheLookupFails()
    {
        var card = NConnectSimulator.CardRecord();
        card["IdExpiry"] = "2030-01-01T00:00:00";
        _simulator.WithPlayer(card: card);
        _simulator.Settings.TimeZone = null;

        Assert.Equal(PlayerErrors.SystemUnavailable, (await SwipeAsync()).Error);
    }

    [Fact]
    public async Task SwipedCardNotOnThePlayer_IsRejected()
    {
        var card = NConnectSimulator.CardRecord();
        card["Track1"] = "000";
        _simulator.WithPlayer(card: card);

        Assert.Equal(PlayerErrors.CardInactive, (await SwipeAsync()).Error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("/PlayerStop")]
    [InlineData("/Card")]
    public async Task AnyFailedRead_FailsTheLookup_InsteadOfSkippingACheck(string path)
    {
        _simulator.WithPlayer();
        _simulator.Respond($"PlayerInfo/{NConnectSimulator.PlayerId}{path}", Response.Create().WithStatusCode(500), priority: 1);

        Assert.Equal(PlayerErrors.SystemUnavailable, (await SwipeAsync()).Error);
    }

    [Theory]
    [InlineData(301, "text/html", "")] // merged player: format unknown (O-04), never followed
    [InlineData(401, "application/json", """{"Message":"Authorization has been denied for this request."}""")]
    [InlineData(404, "text/html", "<html>not found</html>")] // unknown route, not "no match"
    [InlineData(404, "application/json", "not json")]
    [InlineData(400, "application/json", """{"ErrorCode":"E99999"}""")]
    [InlineData(503, "text/html", "<html>unavailable</html>")]
    [InlineData(200, "text/html", "<html>surprise</html>")]
    [InlineData(200, "application/json", "null")]
    public async Task UnknownAnswers_AreSystemUnavailable(int status, string contentType, string body)
    {
        _simulator.Respond("PlayerInfo", Response.Create().WithStatusCode(status)
            .WithHeader("Content-Type", contentType).WithHeader("Location", "/elsewhere").WithBody(body));

        Assert.Equal(PlayerErrors.SystemUnavailable, (await SwipeAsync()).Error);
        Assert.DoesNotContain(_simulator.RequestedUrls, u => u.Contains("elsewhere", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ServerError_IsRetriedOnce()
    {
        _simulator.Respond("PlayerInfo", Response.Create().WithStatusCode(503));

        Assert.Equal(PlayerErrors.SystemUnavailable, (await SwipeAsync()).Error);
        Assert.Equal(2, _simulator.RequestedUrls.Count);
    }

    [Fact]
    public async Task SlowAnswer_TimesOut()
    {
        using var simulator = new NConnectSimulator(attemptTimeout: TimeSpan.FromMilliseconds(100));
        simulator.Respond("PlayerInfo", Response.Create().WithStatusCode(200).WithDelay(TimeSpan.FromSeconds(3)));

        var result = await simulator.Lookup.FindByCardAsync(NConnectSimulator.Card, Property, Token);

        Assert.Equal(PlayerErrors.SystemUnavailable, result.Error);
    }

    [Fact]
    public async Task WithoutAToken_NothingIsSent()
    {
        _simulator.WithPlayer();
        _simulator.Service<NConnectTokenCache>().Set(new NConnectAccessToken("old", NConnectSimulator.Now));

        Assert.Equal(PlayerErrors.SystemUnavailable, (await SwipeAsync()).Error);
        Assert.Empty(_simulator.RequestedUrls);
    }

    [Fact]
    public async Task CallerCancellation_IsNotHidden()
    {
        _simulator.WithPlayer();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            _simulator.Lookup.FindByCardAsync(NConnectSimulator.Card, Property, new CancellationToken(canceled: true)));
    }

    [Fact]
    public async Task Logs_NeverHoldCardPlayerOrToken()
    {
        _simulator.WithPlayer();
        await SwipeAsync();
        _simulator.Respond($"PlayerInfo/{NConnectSimulator.PlayerId}/Card", Response.Create().WithStatusCode(500).WithBody("StackTrace-marker"), priority: 1);
        await SwipeAsync();

        Assert.Contains("player-cards", _simulator.Logs.Text, StringComparison.Ordinal);
        foreach (var secret in (string[])[NConnectSimulator.Card, NConnectSimulator.PlayerId, "Samplesurname", "test-token", "StackTrace-marker"])
        {
            Assert.DoesNotContain(secret, _simulator.Logs.Text, StringComparison.Ordinal);
        }
    }

    public void Dispose() => _simulator.Dispose();
}
