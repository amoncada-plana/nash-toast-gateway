using System.Net;
using System.Text;

using Microsoft.Extensions.Options;

using Plana.Toast.Gateway.Adapters.NConnect.Auth;

namespace Plana.Toast.Gateway.Adapters.NConnect.Tests.Auth;

/// <summary>Token request and response per nConnect API v1.8.4021, p. 17.</summary>
public sealed class NConnectTokenClientTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 24, 12, 0, 0, TimeSpan.Zero);

    private static readonly NConnectOptions Settings = new()
    {
        TokenEndpoint = new Uri("https://ids.example.test/connect/token"),
        ClientId = "client-id",
        ClientSecret = "client-secret",
        Username = "svc user",
        Password = "p@ss&word",
        Scope = "realm",
    };

    private const string SampleToken =
        """{"access_token":"eyJ.sample","token_type":"urn:ietf:params:oauth:token-type:jwt","expires_in":59,"refresh_token":null}""";

    [Fact]
    public async Task RequestToken_SendsBasicAuthAndPasswordGrantForm()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, SampleToken);

        await CreateClient(handler).RequestTokenAsync(TestContext.Current.CancellationToken);

        var request = handler.Request!;
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(Settings.TokenEndpoint, request.RequestUri);
        Assert.Equal("Basic", request.Headers.Authorization?.Scheme);
        Assert.Equal("client-id:client-secret", Encoding.UTF8.GetString(Convert.FromBase64String(request.Headers.Authorization!.Parameter!)));
        Assert.Equal("application/x-www-form-urlencoded", request.Content?.Headers.ContentType?.MediaType);
        Assert.Equal("grant_type=password&username=svc+user&password=p%40ss%26word&scope=realm", handler.RequestBody);
    }

    [Fact]
    public async Task RequestToken_ParsesTokenAndExpiry()
    {
        var token = await CreateClient(new RecordingHandler(HttpStatusCode.OK, SampleToken))
            .RequestTokenAsync(TestContext.Current.CancellationToken);

        Assert.Equal("eyJ.sample", token.Value);
        Assert.Equal(Now.AddSeconds(59), token.ExpiresAt);
        Assert.DoesNotContain("eyJ.sample", token.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task RequestToken_ThrowsOnHttpError_WithoutLeakingSecrets(HttpStatusCode status)
    {
        var ex = await Assert.ThrowsAsync<NConnectAuthenticationException>(() =>
            CreateClient(new RecordingHandler(status, "{}")).RequestTokenAsync(TestContext.Current.CancellationToken));

        Assert.Contains(((int)status).ToString(System.Globalization.CultureInfo.InvariantCulture), ex.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("client-secret", ex.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("p@ss&word", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"token_type":"x","expires_in":59}""")]
    [InlineData("""{"access_token":"","expires_in":59}""")]
    [InlineData("""{"access_token":"eyJ","expires_in":0}""")]
    [InlineData("""{"access_token":"eyJ"}""")]
    public async Task RequestToken_ThrowsOnUnusableToken(string body)
    {
        await Assert.ThrowsAsync<NConnectAuthenticationException>(() =>
            CreateClient(new RecordingHandler(HttpStatusCode.OK, body)).RequestTokenAsync(TestContext.Current.CancellationToken));
    }

    private static NConnectTokenClient CreateClient(HttpMessageHandler handler) =>
        new(new HttpClient(handler), Options.Create(Settings), new ManualClock(Now));
}
