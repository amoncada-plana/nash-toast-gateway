using System.Net;

using Plana.Toast.Gateway.Adapters.NConnect.Auth;

namespace Plana.Toast.Gateway.Adapters.NConnect.Tests.Auth;

/// <summary>D-07: token held in memory, never fetched on the hot path.</summary>
public sealed class NConnectTokenCacheAndHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 24, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Cache_ReturnsTokenUntilExpiry()
    {
        var clock = new ManualClock(Now);
        var cache = new NConnectTokenCache(clock);
        cache.Set(new NConnectAccessToken("t1", Now.AddSeconds(59)));

        Assert.True(cache.TryGetValid(out var token));
        Assert.Equal("t1", token!.Value);

        clock.Now = Now.AddSeconds(59);
        Assert.False(cache.TryGetValid(out _));
    }

    [Fact]
    public void Cache_IsEmptyBeforeFirstToken()
    {
        Assert.False(new NConnectTokenCache(new ManualClock(Now)).TryGetValid(out _));
    }

    [Fact]
    public async Task BearerHandler_AddsBearerHeader()
    {
        var cache = new NConnectTokenCache(new ManualClock(Now));
        cache.Set(new NConnectAccessToken("t1", Now.AddSeconds(59)));
        var inner = new RecordingHandler(HttpStatusCode.OK, "{}");
        using var client = new HttpClient(new NConnectBearerHandler(cache) { InnerHandler = inner });

        await client.GetAsync(new Uri("https://nconnect.example.test/api/v2/PlayerInfo/1"), TestContext.Current.CancellationToken);

        Assert.Equal("Bearer", inner.Request?.Headers.Authorization?.Scheme);
        Assert.Equal("t1", inner.Request?.Headers.Authorization?.Parameter);
    }

    [Fact]
    public async Task BearerHandler_FailsFast_WhenNoValidToken()
    {
        var inner = new RecordingHandler(HttpStatusCode.OK, "{}");
        using var client = new HttpClient(new NConnectBearerHandler(new NConnectTokenCache(new ManualClock(Now))) { InnerHandler = inner });

        await Assert.ThrowsAsync<NConnectAuthenticationException>(() =>
            client.GetAsync(new Uri("https://nconnect.example.test/api/v2/PlayerInfo/1"), TestContext.Current.CancellationToken));
        Assert.Null(inner.Request);
    }

    [Theory]
    [InlineData(59, 30, 29)]
    [InlineData(59, 58, 1)]
    [InlineData(59, 59, 1)]
    [InlineData(3600, 30, 3570)]
    public void NextRenewalDelay_RenewsBeforeExpiry(int expiresInSeconds, int renewBeforeSeconds, int expectedSeconds)
    {
        var delay = NConnectTokenRenewalService.NextRenewalDelay(
            Now.AddSeconds(expiresInSeconds), Now, TimeSpan.FromSeconds(renewBeforeSeconds));

        Assert.Equal(TimeSpan.FromSeconds(expectedSeconds), delay);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 4)]
    [InlineData(4, 8)]
    [InlineData(5, 10)]
    [InlineData(50, 10)]
    public void RetryDelay_BacksOffUpToTenSeconds(int failures, int expectedSeconds)
    {
        Assert.Equal(TimeSpan.FromSeconds(expectedSeconds), NConnectTokenRenewalService.RetryDelay(failures));
    }
}
