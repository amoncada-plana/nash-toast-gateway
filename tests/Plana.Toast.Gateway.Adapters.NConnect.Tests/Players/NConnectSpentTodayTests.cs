using System.Text.Json.Nodes;

using Plana.Toast.Gateway.Adapters.NConnect.Players;
using Plana.Toast.Gateway.Adapters.NConnect.Postings;
using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

using WireMock.ResponseBuilders;

namespace Plana.Toast.Gateway.Adapters.NConnect.Tests.Players;

/// <summary>
/// Today's spending for the D-49 daily limit, from the account's transactions (V-14: newest first, signed amounts, server
/// local time). The simulator clock is 15 Dec 2026 20:00 UTC = 12:00 Pacific; the gaming day started at 03:00 Pacific.
/// </summary>
public sealed class NConnectSpentTodayTests : IDisposable
{
    private const string Account = "17";
    private const string Path = $"PlayerInfo/{NConnectSimulator.PlayerId}/Accounts/{Account}/Transactions";
    private const string DebitKey = "D0123456789ABCDEFGH";
    private const string CreditKey = "C0123456789ABCDEFGH";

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

    private readonly NConnectSimulator _simulator = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task<Result<decimal>> SpentAsync() => _simulator.Lookup.GetSpentTodayAsync(
        new PlayerRef(NConnectPlayerLookup.SystemKey, NConnectSimulator.PlayerId), Account, Property, Token);

    [Fact]
    public async Task CountsTodaysWithdrawals_LessTheGatewaysOwnReturns_AndStopsAtYesterday()
    {
        _simulator.Json(Path, Page(
            Row("2026-12-15T11:30:00", 30m, CreditKey), // the gateway returned its debit below
            Row("2026-12-15T11:00:00", -20m), // posted by another system: still counts (D-49)
            Row("2026-12-15T10:00:00", -30m, DebitKey),
            Row("2026-12-15T09:00:00", 50m), // a deposit that is not a return: not counted
            Row("2026-12-15T03:00:00", -5.25m), // the gaming day's first second
            Row("2026-12-15T02:59:59", -100m))); // the previous gaming day

        var spent = await SpentAsync();

        Assert.Equal(25.25m, spent.Value);
    }

    [Fact]
    public async Task ReturnOfAnEarlierDaysDebit_DoesNotRaiseTodaysLimit()
    {
        _simulator.Json(Path, Page(
            Row("2026-12-15T10:00:00", 40m, CreditKey),
            Row("2026-12-15T09:00:00", -25m),
            Row("2026-12-15T01:00:00", -40m, DebitKey)));

        Assert.Equal(25m, (await SpentAsync()).Value);
    }

    [Fact]
    public async Task ReadsTheNextPages_UntilYesterday()
    {
        _simulator.Json(Path, Page(next: "500", Row("2026-12-15T11:00:00", -10m)));
        _simulator.TransactionPage(Path, "500", Page(next: "400", Row("2026-12-15T08:00:00", -15m)));
        _simulator.TransactionPage(Path, "400", Page(next: "300", Row("2026-12-14T23:00:00", -99m)));

        Assert.Equal(25m, (await SpentAsync()).Value);
        Assert.Equal(3, _simulator.RequestedUrls.Count);
    }

    [Fact]
    public async Task NoTransactions_NothingSpent()
    {
        _simulator.Error(Path, 404, "E20041");

        Assert.Equal(0m, (await SpentAsync()).Value);
    }

    [Fact]
    public async Task MoreReturnedThanTaken_NeverBelowZero()
    {
        _simulator.Json(Path, Page(
            Row("2026-12-15T11:00:00", 30m, CreditKey),
            Row("2026-12-15T10:00:00", -10m, DebitKey)));

        Assert.Equal(0m, (await SpentAsync()).Value);
    }

    [Fact]
    public async Task SystemDown_IsAFailure()
    {
        _simulator.Respond(Path, NConnectSimulator.ErrorBody(500, "E99999"));

        Assert.Equal(PlayerErrors.SystemUnavailable, (await SpentAsync()).Error);
    }

    [Fact]
    public async Task RowWithoutADate_IsAFailure()
    {
        var row = Row("2026-12-15T11:00:00", -10m);
        row.Remove("CreateDateTime");
        _simulator.Json(Path, Page(row));

        Assert.Equal(PlayerErrors.SystemUnavailable, (await SpentAsync()).Error);
        Assert.Contains("without CreateDateTime or Amount", _simulator.Logs.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RowWithoutAnAmount_AfterYesterday_IsNotRead()
    {
        var old = Row("2026-12-14T11:00:00", -10m);
        old.Remove("Amount");
        _simulator.Json(Path, Page(Row("2026-12-15T11:00:00", -7m), Row("2026-12-14T23:00:00", -1m), old));

        Assert.Equal(7m, (await SpentAsync()).Value);
    }

    [Fact]
    public void SpentToday_NoRows_IsZero() =>
        Assert.Equal(0m, NConnectPlayerLookup.SpentToday([]));

    [Fact]
    public void SpentToday_CountsEveryWithdrawal_LessTheReturnsOfTodaysDebits()
    {
        decimal spent = NConnectPlayerLookup.SpentToday(
        [
            Transaction(30m, CreditKey), // returns DebitKey below
            Transaction(-20m), // posted by another system
            Transaction(-30m, DebitKey),
            Transaction(50m), // a deposit, not a return
            Transaction(5m, "C" + new string('1', 18)), // a credit whose debit is not one of today's
            Transaction(0m, DebitKey),
        ]);

        Assert.Equal(20m, spent);
    }

    [Fact]
    public void SpentToday_MoreReturnedThanTaken_IsZero() =>
        Assert.Equal(0m, NConnectPlayerLookup.SpentToday([Transaction(-10m, DebitKey), Transaction(30m, CreditKey)]));

    [Fact]
    public void SpentToday_KeyThatIsNotAGatewayKey_IsNotAReturn() =>
        Assert.Equal(10m, NConnectPlayerLookup.SpentToday([Transaction(-10m, "D-not-a-key"), Transaction(10m, "C-not-a-key")]));

    [Fact]
    public async Task TooManyPagesToday_IsAFailure()
    {
        _simulator.Json(Path, Page(next: "1", Row("2026-12-15T11:00:00", -1m)));
        for (var page = 1; page <= NConnectPlayerLookup.MaxTransactionPages; page++)
        {
            _simulator.TransactionPage(Path, $"{page}", Page(next: $"{page + 1}", Row("2026-12-15T11:00:00", -1m)));
        }

        Assert.Equal(PlayerErrors.SystemUnavailable, (await SpentAsync()).Error);
        Assert.Equal(NConnectPlayerLookup.MaxTransactionPages, _simulator.RequestedUrls.Count);
    }

    [Fact]
    public async Task RolloverNotRead_IsAFailure_WithoutACall()
    {
        _simulator.Settings.GamingDayRollover = null;

        Assert.Equal(PlayerErrors.SystemUnavailable, (await SpentAsync()).Error);
        Assert.Empty(_simulator.RequestedUrls);
    }

    [Theory]
    [InlineData("2026-12-15T20:00:00Z", "2026-12-15T03:00:00")] // noon Pacific
    [InlineData("2026-12-15T10:59:59Z", "2026-12-14T03:00:00")] // 02:59:59 Pacific: still yesterday's gaming day
    [InlineData("2026-12-15T11:00:00Z", "2026-12-15T03:00:00")] // 03:00 Pacific
    public void GamingDayStart_IsTheRolloverInTheServerZone(string utcNow, string expected)
    {
        var start = _simulator.Settings.GamingDayStart(DateTimeOffset.Parse(utcNow, System.Globalization.CultureInfo.InvariantCulture));

        Assert.Equal(DateTime.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), start);
    }

    [Theory]
    [InlineData("https://host/ATI.nConnectOasis/api/v1/PlayerInfo/1/Accounts/17/Transactions?$skip=278705", "278705")]
    [InlineData("PlayerInfo/1/Accounts/17/Transactions?%24top=100&%24skip=12", "12")]
    [InlineData("PlayerInfo/1/Accounts/17/Transactions", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void NextSkip_IsReadFromTheLink(string? link, string? expected) =>
        Assert.Equal(expected, NConnectPlayerLookup.NextSkip(link));

    public void Dispose() => _simulator.Dispose();

    private static JsonObject Row(string createDateTime, decimal amount, string? externalId = null) => new()
    {
        ["TransactionId"] = "1",
        ["TransactionType"] = amount < 0 ? "5" : "2",
        ["ExternalTransactionId"] = externalId,
        ["Amount"] = amount,
        ["CreateDateTime"] = createDateTime,
    };

    private static NConnectTransaction Transaction(decimal amount, string? externalId = null) => new()
    {
        Amount = amount,
        ExternalTransactionId = externalId,
        CreateDateTime = new DateTime(2026, 12, 15, 11, 0, 0, DateTimeKind.Unspecified),
    };

    private static JsonObject Page(params JsonObject[] rows) => Page(next: null, rows);

    private static JsonObject Page(string? next, params JsonObject[] rows) => new()
    {
        ["Items"] = new JsonArray([.. rows]),
        ["NextPageLink"] = next is null ? null : $"https://sim/{Path}?$skip={next}",
    };
}
