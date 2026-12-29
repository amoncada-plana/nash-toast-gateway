using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Plana.Toast.Gateway.Infrastructure.Toast;

namespace Plana.Toast.Gateway.Infrastructure.Tests.Toast;

public sealed class ToastApiOptionsTests
{
    public static TheoryData<string, Action<ToastApiOptions>> Mistakes => new()
    {
        { "BaseUrl", o => o.BaseUrl = null },
        { "BaseUrl", o => o.BaseUrl = new Uri("http://toast.test/") },
        { "BaseUrl", o => o.BaseUrl = new Uri("https://toast.test/api") },
        { "ClientId", o => o.ClientId = " " },
        { "ClientSecret", o => o.ClientSecret = string.Empty },
        { "RequestTimeout", o => o.RequestTimeout = TimeSpan.Zero },
        { "RenewBeforeExpiry", o => o.RenewBeforeExpiry = TimeSpan.FromHours(2) },
    };

    [Theory]
    [MemberData(nameof(Mistakes), DisableDiscoveryEnumeration = true)]
    public void MissingOrInvalidSetting_StopsTheHost_WithoutPrintingTheSecret(string field, Action<ToastApiOptions> breakIt)
    {
        var services = new ServiceCollection();
        services.AddToastApi().Configure(o =>
        {
            o.BaseUrl = new Uri("https://toast.test/");
            o.ClientId = "test-id";
            o.ClientSecret = "test-secret";
            breakIt(o);
        });

        var ex = Assert.Throws<OptionsValidationException>(
            () => services.BuildServiceProvider().GetRequiredService<IOptions<ToastApiOptions>>().Value);

        Assert.Contains($"Toast:{field}", ex.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("test-secret", ex.Message, StringComparison.Ordinal);
    }
}
