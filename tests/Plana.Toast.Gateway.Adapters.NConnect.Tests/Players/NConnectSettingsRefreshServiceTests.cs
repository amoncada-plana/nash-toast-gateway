using System.Text.Json.Nodes;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using Plana.Toast.Gateway.Adapters.NConnect.Players;

namespace Plana.Toast.Gateway.Adapters.NConnect.Tests.Players;

public sealed class NConnectSettingsRefreshServiceTests : IDisposable
{
    private readonly NConnectSimulator _simulator = new();

    private Task<bool> RefreshAsync() => _simulator.Service<IEnumerable<IHostedService>>().OfType<NConnectSettingsRefreshService>().Single()
        .RefreshAsync(_simulator.Client, TestContext.Current.CancellationToken);

    private void Setting(string name, string value) =>
        _simulator.Json($"propertyinfo/Setting/{name}", new JsonObject { ["SettingName"] = name, ["SettingValue"] = value });

    [Fact]
    public async Task ReadsTheThreeSettings_ByName()
    {
        Setting("PtsPerDollar", "400");
        Setting("Server.TimeZone", "Eastern Standard Time");
        Setting("TimeRollover", "6:30 AM");

        Assert.True(await RefreshAsync());

        Assert.Equal(400, _simulator.Settings.PointsPerDollar);
        Assert.Equal("Eastern Standard Time", _simulator.Settings.TimeZone?.Id);
        Assert.Equal(new TimeSpan(6, 30, 0), _simulator.Settings.GamingDayRollover);
        Assert.DoesNotContain(_simulator.RequestedUrls, u => u.EndsWith("/Setting", StringComparison.OrdinalIgnoreCase)); // O-46
    }

    [Theory]
    [InlineData("150")]
    [InlineData("0")]
    [InlineData("-100")]
    [InlineData("abc")]
    public async Task InvalidRate_KeepsTheLastGoodOne_AndIsReported(string value)
    {
        Setting("PtsPerDollar", value);
        Setting("Server.TimeZone", "Pacific Standard Time");

        Assert.False(await RefreshAsync());

        Assert.Equal(100, _simulator.Settings.PointsPerDollar);
        Assert.Contains("Error OASIS setting PtsPerDollar", _simulator.Logs.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("3:00 AM", 3, 0)]
    [InlineData("12:15 AM", 0, 15)]
    [InlineData("1:00 PM", 13, 0)]
    [InlineData("04:45", 4, 45)]
    public async Task Rollover_IsReadAsATimeOfDay(string value, int hours, int minutes)
    {
        Setting("PtsPerDollar", "100");
        Setting("Server.TimeZone", "Pacific Standard Time");
        Setting("TimeRollover", value);

        Assert.True(await RefreshAsync());

        Assert.Equal(new TimeSpan(hours, minutes, 0), _simulator.Settings.GamingDayRollover);
    }

    [Fact]
    public async Task InvalidRollover_KeepsTheLastGoodOne_AndIsReported()
    {
        Setting("PtsPerDollar", "100");
        Setting("Server.TimeZone", "Pacific Standard Time");
        Setting("TimeRollover", "after close");

        Assert.False(await RefreshAsync());

        Assert.Equal(TimeSpan.FromHours(3), _simulator.Settings.GamingDayRollover);
        Assert.Contains("Error OASIS setting TimeRollover", _simulator.Logs.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UnknownSetting_KeepsTheLastGoodValues()
    {
        _simulator.Error("propertyinfo/Setting/PtsPerDollar", 404, "E30152");
        _simulator.Error("propertyinfo/Setting/Server.TimeZone", 404, "E30152");

        Assert.False(await RefreshAsync());

        Assert.Equal(100, _simulator.Settings.PointsPerDollar);
        Assert.NotNull(_simulator.Settings.TimeZone);
        Assert.NotNull(_simulator.Settings.GamingDayRollover);
    }

    public void Dispose() => _simulator.Dispose();
}
