using Plana.Toast.Gateway.Adapters.NConnect.Auth;

namespace Plana.Toast.Gateway.Adapters.NConnect.Tests.Auth;

public sealed class NConnectOptionsValidatorTests
{
    private static NConnectOptions Valid() => new()
    {
        BaseUrl = new Uri("https://nconnect.example.test/ATI.nConnectOasis/api/v1/"),
        TokenEndpoint = new Uri("https://ids.example.test/connect/token"),
        ClientId = "id",
        ClientSecret = "very-secret",
        Username = "user",
        Password = "pw-value",
        Scope = "realm",
    };

    [Fact]
    public void ValidOptions_Pass()
    {
        Assert.True(new NConnectOptionsValidator().Validate(null, Valid()).Succeeded);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5001)]
    public void PostingTimeoutOutOfRange_Fails(int milliseconds)
    {
        var options = Valid();
        options.PostingTimeout = TimeSpan.FromMilliseconds(milliseconds);

        var result = new NConnectOptionsValidator().Validate(null, options);

        Assert.Contains(nameof(NConnectOptions.PostingTimeout), result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void HttpEndpoint_Fails()
    {
        var options = Valid();
        options.TokenEndpoint = new Uri("http://ids.example.test/connect/token");

        Assert.True(new NConnectOptionsValidator().Validate(null, options).Failed);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("http://nconnect.example.test/ATI.nConnectOasis/api/v1/")]
    [InlineData("https://nconnect.example.test/ATI.nConnectOasis/api/v1")]
    public void InvalidBaseUrl_Fails(string? baseUrl)
    {
        var options = Valid();
        options.BaseUrl = baseUrl is null ? null : new Uri(baseUrl);

        var result = new NConnectOptionsValidator().Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(nameof(NConnectOptions.BaseUrl), result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void MissingValues_FailWithoutEchoingSecrets()
    {
        var options = Valid();
        options.Username = " ";
        options.RenewBeforeExpiry = TimeSpan.FromSeconds(90);

        var result = new NConnectOptionsValidator().Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(nameof(NConnectOptions.Username), result.FailureMessage, StringComparison.Ordinal);
        Assert.Contains(nameof(NConnectOptions.RenewBeforeExpiry), result.FailureMessage, StringComparison.Ordinal);
        Assert.DoesNotContain("very-secret", result.FailureMessage, StringComparison.Ordinal);
        Assert.DoesNotContain("pw-value", result.FailureMessage, StringComparison.Ordinal);
    }
}
