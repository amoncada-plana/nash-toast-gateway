using System.Text.Json;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Plana.Toast.Gateway.Api.Loyalty;
using Plana.Toast.Gateway.Application.Ledger;
using Plana.Toast.Gateway.Application.Offers;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Tests.Shared;

namespace Plana.Toast.Gateway.Api.Tests.Loyalty;

public sealed class LoyaltyEndpointTests
{
    private const string Accept = """{"transactionStatus":"ACCEPT"}""";

    [Fact]
    public async Task Inquire_Swipe_ReturnsTheToastResponse_AndTheTokenWorksAfterwards()
    {
        await using var gateway = await GatewayUnderTest.StartAsync();

        var (status, body) = await gateway.InquireAsync(GatewayUnderTest.Card);

        Assert.Equal(200, status);
        using var json = JsonDocument.Parse(body);
        var check = json.RootElement.GetProperty("checkResponse");
        var account = check.GetProperty("accountInfo");
        Assert.Equal("12,500", account.GetProperty("pointsBalance").GetString());
        Assert.Equal("Comp $45.00 · Points 12,500 (≈ $125.00)", check.GetProperty("userMessage").GetString());
        Assert.Equal(0, check.GetProperty("offers").GetArrayLength());
        Assert.Equal(0, check.GetProperty("redemptionLimit").GetProperty("maxRedemptions").GetInt32());

        var token = account.GetProperty("identifier").GetString()!;
        Assert.StartsWith("pt.1.", token, StringComparison.Ordinal);
        Assert.Equal((200, body), await gateway.InquireAsync(token));
    }

    [Fact]
    public async Task Search_ReturnsNamesOnly()
    {
        await using var gateway = await GatewayUnderTest.StartAsync();

        var (status, body) = await gateway.SendAsync("LOYALTY_SEARCH", Search("\"lastName\":\"Samplesurname\""));

        Assert.Equal(200, status);
        Assert.Contains("\"firstName\":\"Pat\"", body, StringComparison.Ordinal);
        Assert.DoesNotContain("pointsBalance", body, StringComparison.Ordinal);
        Assert.Equal(
            (404, """{"transactionStatus":"ERROR_ACCOUNT_INVALID"}"""),
            await gateway.SendAsync("LOYALTY_SEARCH", Search("\"lastName\":\"Nobody\"")));
    }

    [Theory]
    [InlineData("LOYALTY_REDEEM", """{"checkTransactionInformation":{"loyaltyIdentifier":"tok","redemptions":[]}}""")]
    [InlineData("LOYALTY_REDEEM", """{"checkTransactionInformation":{"check":{"selections":[]}}}""")] // no loyalty account
    [InlineData("LOYALTY_ACCRUE", "{}")] // T-50: also sent without a loyalty account
    [InlineData("LOYALTY_REVERSE", """{"reverseTransactionInformation":{"transactionId":"t-1"}}""")]
    public async Task RedeemAccrueReverse_AreAccepted_AlsoWhenReplayed(string type, string body)
    {
        await using var gateway = await GatewayUnderTest.StartAsync();

        Assert.Equal((200, Accept), await gateway.SendAsync(type, body));
        Assert.Equal((200, Accept), await gateway.SendAsync(type, body));
        Assert.Equal(0, gateway.Players.Calls);
    }

    [Theory]
    [InlineData("LOYALTY_SIGNUP", "ERROR_ACCOUNT_INVALID")]
    [InlineData("LOYALTY_TRANSFER", "ERROR_INVALID_TOAST_TRANSACTION_TYPE")]
    [InlineData("LOYALTY_UNKNOWN", "ERROR_INVALID_TOAST_TRANSACTION_TYPE")]
    [InlineData("TENDER_SEARCH", "ERROR_INVALID_TOAST_TRANSACTION_TYPE")]
    public async Task UnsupportedTypes_AreDeclined(string type, string code)
    {
        await using var gateway = await GatewayUnderTest.StartAsync();

        Assert.Equal((400, Status(code)), await gateway.SendAsync(type, "{}"));
        Assert.Contains(type, gateway.Logs, StringComparison.Ordinal); // D-22: each occurrence is logged
    }

    [Theory]
    [InlineData(null)]
    [InlineData("wrong-key-0123456789-0123456789-0123456789")]
    [InlineData("Bearer " + GatewayUnderTest.ApiKey)]
    public async Task WrongApiKey_IsRefused_BeforeAnythingElse(string? key)
    {
        await using var gateway = await GatewayUnderTest.StartAsync();

        var reply = await gateway.InquireAsync(GatewayUnderTest.Card, r =>
        {
            r.Headers.Remove("Authorization");
            if (key is not null)
            {
                r.Headers.TryAddWithoutValidation("Authorization", key);
            }
        });

        Assert.Equal((400, Status("ERROR_INVALID_TOKEN")), reply);
        Assert.Equal(0, gateway.Players.Calls);
        Assert.DoesNotContain("0123456789-0123456789", gateway.Logs, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PreviousApiKey_IsAcceptedDuringRotation()
    {
        await using var gateway = await GatewayUnderTest.StartAsync();

        var (status, _) = await gateway.InquireAsync(GatewayUnderTest.Card, r =>
        {
            r.Headers.Remove("Authorization");
            r.Headers.TryAddWithoutValidation("Authorization", GatewayUnderTest.PreviousApiKey);
        });

        Assert.Equal(200, status);
    }

    [Theory]
    [InlineData("Toast-Restaurant-External-ID", "unknown", "ERROR_INVALID_RESTAURANT")]
    [InlineData("Toast-Restaurant-External-ID", null, "ERROR_INVALID_RESTAURANT")]
    [InlineData("Toast-Transaction-GUID", null, "ERROR_INVALID_INPUT_PROPERTIES")]
    [InlineData("Toast-Transaction-Type", null, "ERROR_INVALID_TOAST_TRANSACTION_TYPE")]
    [InlineData("Toast-Transaction-Type", "LOYALTY_SEARCH", "ERROR_INVALID_INPUT_PROPERTIES")] // differs from the body
    public async Task WrongHeaders_AreRefused(string header, string? value, string code)
    {
        await using var gateway = await GatewayUnderTest.StartAsync();

        var reply = await gateway.InquireAsync(GatewayUnderTest.Card, r =>
        {
            r.Headers.Remove(header);
            if (value is not null)
            {
                r.Headers.Add(header, value);
            }
        });

        Assert.Equal((400, Status(code)), reply);
    }

    [Theory]
    [InlineData("LOYALTY_INQUIRE", "")]
    [InlineData("LOYALTY_INQUIRE", "null")]
    [InlineData("LOYALTY_INQUIRE", "{not json")]
    [InlineData("LOYALTY_INQUIRE", "{}")]
    [InlineData("LOYALTY_INQUIRE", """{"checkTransactionInformation":{"loyaltyIdentifier":""}}""")]
    [InlineData("LOYALTY_SEARCH", "{}")]
    [InlineData("LOYALTY_SEARCH", """{"searchTransactionInformation":{"searchCriteria":{}}}""")]
    [InlineData("LOYALTY_SEARCH", """{"searchTransactionInformation":{"searchCriteria":{"phone":"555-0100"}}}""")]
    [InlineData("LOYALTY_SEARCH", """{"searchTransactionInformation":{"searchCriteria":{"lastName":"a,CardSwipe=1"}}}""")]
    [InlineData("LOYALTY_REDEEM", "{}")]
    [InlineData("LOYALTY_REDEEM", """{"checkTransactionInformation":{"redemptions":[{"identifier":"o"}]}}""")]
    [InlineData("LOYALTY_REVERSE", "{}")]
    [InlineData("LOYALTY_REVERSE", """{"reverseTransactionInformation":{"transactionId":""}}""")]
    public async Task InvalidBody_IsRefused(string type, string body)
    {
        await using var gateway = await GatewayUnderTest.StartAsync();

        Assert.Equal((400, Status("ERROR_INVALID_INPUT_PROPERTIES")), await gateway.SendAsync(type, body));
        Assert.Equal(0, gateway.Players.Calls);
    }

    [Fact]
    public async Task RejectedPlayer_IsAccountInvalid_AndTheReasonIsLogged()
    {
        await using var gateway = await GatewayUnderTest.StartAsync();
        gateway.Players.Add(GatewayUnderTest.Card, InMemoryPlayerLookup.Player() with { IsPinProtected = true });

        Assert.Equal((400, Status("ERROR_ACCOUNT_INVALID")), await gateway.InquireAsync(GatewayUnderTest.Card));
        Assert.Contains("player.pin_protected", gateway.Logs, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SystemDown_Deadline_AndUnexpectedErrors_AreHttp500()
    {
        await using var gateway = await GatewayUnderTest.StartAsync(("Toast:RequestDeadline", "00:00:00.200"));

        gateway.Players.IsDown = true;
        Assert.Equal((500, ""), await gateway.InquireAsync(GatewayUnderTest.Card));

        gateway.Players.IsDown = false;
        gateway.Players.Hangs = true;
        Assert.Equal((500, ""), await gateway.InquireAsync(GatewayUnderTest.Card));

        gateway.Players.Hangs = false;
        gateway.Players.Throws = new InvalidOperationException("boom");
        Assert.Equal((500, ""), await gateway.InquireAsync(GatewayUnderTest.Card));
        Assert.Contains("boom", gateway.Logs, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Logs_NeverHoldCardNamePlayerKeyOrToken()
    {
        await using var gateway = await GatewayUnderTest.StartAsync();

        var (_, body) = await gateway.InquireAsync(GatewayUnderTest.Card);
        using var json = JsonDocument.Parse(body);
        var token = json.RootElement.GetProperty("checkResponse").GetProperty("accountInfo").GetProperty("identifier").GetString()!;
        await gateway.InquireAsync(token);
        await gateway.InquireAsync("%B" + GatewayUnderTest.Card + "^");
        await gateway.SendAsync("LOYALTY_INQUIRE", "{\"checkTransactionInformation\":{\"loyaltyIdentifier\":" + GatewayUnderTest.Card + "}}");
        await gateway.SendAsync("LOYALTY_SEARCH", Search("\"lastName\":\"Samplesurname\",\"phone\":\"603555010\""));

        Assert.Contains("LOYALTY_INQUIRE", gateway.Logs, StringComparison.Ordinal);
        Assert.Contains("22222222-2222-2222-2222-222222222222", gateway.Logs, StringComparison.Ordinal); // correlation ID
        foreach (var secret in (string[])[GatewayUnderTest.Card, "Samplesurname", "900000601", "603555010", token, GatewayUnderTest.ApiKey])
        {
            Assert.DoesNotContain(secret, gateway.Logs, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("Toast:InboundApiKey", "short")]
    [InlineData("Toast:RequestDeadline", "00:00:05")]
    [InlineData("Properties:nash:KeyedAccountNumberAllowed", null)]
    [InlineData("Properties:nash:PlayerSystem", "NOPE")]
    [InlineData("PlayerToken:Keys:1:Key", "AAAA")]
    public async Task InvalidConfiguration_StopsTheHost(string key, string? value) =>
        await Assert.ThrowsAsync<OptionsValidationException>(() => GatewayUnderTest.StartAsync((key, value)));

    [Fact]
    public async Task InquireThenRedeem_OffersComps_AndPostsTheDebitOnce()
    {
        await using var gateway = await GatewayUnderTest.StartAsync();
        // Written with ' for readability; a steak of $40 on an untagged menu.
        const string Selections = "'selections':[{'guid':'s-1','item':{'guid':'steak'},'itemGroup':{'guid':'food'},'quantity':1,'preDiscountPrice':40.00,'price':40.00}]";
        var inquire = Json("{'checkTransactionInformation':{'loyaltyIdentifier':'" + GatewayUnderTest.Card + "','check':{'guid':'check-1'," + Selections + "}}}");
        var redeem = Json(
            "{'checkTransactionInformation':{'loyaltyIdentifier':'" + GatewayUnderTest.Card + "','orderGuid':'order-1',"
            + "'check':{'guid':'check-1','displayNumber':'42'," + Selections + ",'appliedDiscounts':[{'guid':'d-1','discountAmount':40.00}]},"
            + "'redemptions':[{'identifier':'PLAYER_COMPS','appliedDiscountGuid':'d-1','amount':40.00}]}}");

        var (_, offered) = await gateway.SendAsync("LOYALTY_INQUIRE", inquire);
        using (var json = JsonDocument.Parse(offered))
        {
            var offers = json.RootElement.GetProperty("checkResponse").GetProperty("offers");
            Assert.Equal(
                ["PLAYER_COMPS 40.00", "PLAYER_POINTS 40.00"],
                offers.EnumerateArray().Select(o => $"{o.GetProperty("identifier").GetString()} {o.GetProperty("amount").GetDecimal():0.00}"));
        }

        var first = await gateway.SendAsync("LOYALTY_REDEEM", redeem);
        var again = await gateway.SendAsync("LOYALTY_REDEEM", redeem);

        Assert.Equal(200, first.Status);
        Assert.Contains("\"appliedRedemptions\":[{\"identifier\":\"PLAYER_COMPS\"", first.Body, StringComparison.Ordinal);
        Assert.DoesNotContain("rejectedRedemptions", first.Body, StringComparison.Ordinal);
        Assert.Equal(first, again); // D-23: the saved answer
        Assert.Equal(40.00m, Assert.Single(gateway.Postings.Sent).Amount.Units);
        Assert.Equal(LedgerEntryStatus.Posted, Assert.Single(gateway.Ledger.Entries).Status);
    }

    [Fact]
    public async Task Redeem_SameGuidForAnotherPlayer_IsHttp500_AndLoggedWithoutPlayerData()
    {
        await using var gateway = await GatewayUnderTest.StartAsync();
        const string OtherCard = "987654321098765432";
        gateway.Players.Add(OtherCard, InMemoryPlayerLookup.Player("900000602"));

        await gateway.SendAsync("LOYALTY_REDEEM", RedeemBody(GatewayUnderTest.Card));
        var other = await gateway.SendAsync("LOYALTY_REDEEM", RedeemBody(OtherCard));

        Assert.Equal((500, ""), other);
        Assert.Single(gateway.Postings.Sent);
        var logs = gateway.Logs;
        Assert.Contains("was already used for another player", logs, StringComparison.Ordinal);
        Assert.Contains("22222222-2222-2222-2222-222222222222", logs, StringComparison.Ordinal);
        Assert.Contains("check-1", logs, StringComparison.Ordinal);
        Assert.Contains("PLAYER_COMPS 40.00 (discount d-1)", logs, StringComparison.Ordinal);
        Assert.DoesNotContain(OtherCard, logs, StringComparison.Ordinal);
        Assert.DoesNotContain(GatewayUnderTest.Card, logs, StringComparison.Ordinal);
        Assert.DoesNotContain("900000602", logs, StringComparison.Ordinal);
        Assert.DoesNotContain("900000601", logs, StringComparison.Ordinal);
    }

    [Fact]
    public void Production_HasNoLimitSourceYet_SoNothingIsOffered()
    {
        var services = new ServiceCollection();
        services.AddLoyalty(new ConfigurationBuilder().Build());

        var limits = Assert.Single(services, d => d.ServiceType == typeof(IOfferLimitSource));
        Assert.Equal(typeof(UnreadableOfferLimits), limits.ImplementationType);
    }

    private static string Json(string singleQuoted) => singleQuoted.Replace('\'', '"');

    /// <summary>Comps $40 on a $40 check, for the given card.</summary>
    private static string RedeemBody(string card) => Json(
        "{'checkTransactionInformation':{'loyaltyIdentifier':'" + card + "','orderGuid':'order-1',"
        + "'check':{'guid':'check-1','displayNumber':'42','selections':[{'guid':'s-1','item':{'guid':'steak'},'itemGroup':{'guid':'food'},"
        + "'quantity':1,'preDiscountPrice':40.00,'price':40.00}],'appliedDiscounts':[{'guid':'d-1','discountAmount':40.00}]},"
        + "'redemptions':[{'identifier':'PLAYER_COMPS','appliedDiscountGuid':'d-1','amount':40.00}]}}");

    private static string Status(string code) => $$"""{"transactionStatus":"{{code}}"}""";

    private static string Search(string criteria) => "{\"searchTransactionInformation\":{\"searchCriteria\":{" + criteria + "}}}";
}
