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
    public async Task ReadsTheTwoSettings_ByName()
    {
        Setting("PtsPerDollar", "400");
        Setting("Server.TimeZone", "Eastern Standard Time");

        Assert.True(await RefreshAsync());

        Assert.Equal(400, _simulator.Settings.PointsPerDollar);
        Assert.Equal("Eastern Standard Time", _simulator.Settings.TimeZone?.Id);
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

    [Fact]
    public async Task UnknownSetting_KeepsTheLastGoodValues()
    {
        _simulator.Error("propertyinfo/Setting/PtsPerDollar", 404, "E30152");
        _simulator.Error("propertyinfo/Setting/Server.TimeZone", 404, "E30152");

        Assert.False(await RefreshAsync());

        Assert.Equal(100, _simulator.Settings.PointsPerDollar);
        Assert.NotNull(_simulator.Settings.TimeZone);
    }

    public void Dispose() => _simulator.Dispose();
}
