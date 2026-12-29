using System.Text;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Plana.Toast.Gateway.Api.Logging;
using Plana.Toast.Gateway.Api.Loyalty;
using Plana.Toast.Gateway.Application.Ledger;
using Plana.Toast.Gateway.Application.Offers;
using Plana.Toast.Gateway.Application.Ports.Menus;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Tests.Shared;

using Serilog;
using Serilog.Core;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace Plana.Toast.Gateway.Api.Tests.Loyalty;

/// <summary>The loyalty endpoint on real Kestrel (loopback, free port) with the in-memory player system.</summary>
internal sealed class GatewayUnderTest : IAsyncDisposable, ILogEventSink
{
    public const string ApiKey = "test-key-0123456789-0123456789-0123456789";
    public const string PreviousApiKey = "old-key-0123456789-0123456789-0123456789";
    public const string Restaurant = "11111111-1111-1111-1111-111111111111";
    public const string Card = "123456789012345678";

    private readonly StringBuilder _logs = new();
    private WebApplication? _app;

    public InMemoryPlayerLookup Players { get; } = new();

    public InMemoryValuePosting Postings { get; } = new();

    public InMemoryLedgerStore Ledger { get; } = new();

    /// <summary>Menu tags; untagged by default, so the whole check counts.</summary>
    public InMemoryMenuEligibility Menus { get; } = new();

    /// <summary>No limits by default. Production has no limit source yet (P1.8.6), so it offers nothing.</summary>
    public FixedOfferLimits Limits { get; } = new();

    public HttpClient Http { get; } = new(new SocketsHttpHandler { AllowAutoRedirect = false });

    /// <summary>Every log event as JSON, including all properties.</summary>
    public string Logs
    {
        get
        {
            lock (_logs)
            {
                return _logs.ToString();
            }
        }
    }

    public static async Task<GatewayUnderTest> StartAsync(params (string Key, string? Value)[] overrides)
    {
        var gateway = new GatewayUnderTest();
        gateway.Players.Add(Card, InMemoryPlayerLookup.Player());

        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions { EnvironmentName = "Development" });
        var settings = new Dictionary<string, string?>
        {
            ["Toast:InboundApiKey"] = ApiKey,
            ["Toast:InboundApiKeyPrevious"] = PreviousApiKey,
            ["PlayerToken:CurrentKeyId"] = "1",
            ["PlayerToken:Keys:1:Key"] = Convert.ToBase64String(new byte[32]),
            ["Properties:nash:PlayerSystem"] = InMemoryPlayerLookup.SystemKey,
            ["Properties:nash:RestaurantExternalIds:0"] = Restaurant,
            ["Properties:nash:KeyedAccountNumberAllowed"] = "false",
            ["Properties:nash:PointsAccountType"] = "1",
            ["Properties:nash:CompsAccountType"] = "2",
            ["Properties:nash:DebitTransactionType"] = "5",
            ["Properties:nash:PointsEligibleTag"] = "Points eligible",
            ["Properties:nash:CompsEligibleTag"] = "Comp eligible",
            ["Properties:nash:BalanceDisplayTemplate"] = "Comp {Comp} · Points {Points} (≈ {PointsAsDollars})",
        };
        foreach (var (key, value) in overrides)
        {
            settings[key] = value;
        }

        builder.Configuration.AddInMemoryCollection(settings);
        builder.WebHost.UseKestrelCore().UseUrls("http://127.0.0.1:0");
        builder.Services.AddRoutingCore();
        builder.Services.AddSerilog(l => l.MinimumLevel.Verbose().Enrich.FromLogContext()
            .Destructure.With<SensitiveDataPolicy>().WriteTo.Sink(gateway));
        builder.Services.AddLoyalty(builder.Configuration);
        builder.Services.AddKeyedSingleton<IPlayerLookup>(InMemoryPlayerLookup.SystemKey, gateway.Players);
        builder.Services.AddKeyedSingleton<IValuePosting>(InMemoryPlayerLookup.SystemKey, gateway.Postings);
        builder.Services.AddSingleton<ILedgerStore>(gateway.Ledger);
        builder.Services.AddSingleton<ICheckLock>(new InMemoryCheckLock());
        builder.Services.AddSingleton<IIdentifierHasher>(new Sha256IdentifierHasher());
        builder.Services.AddSingleton<IMenuEligibilitySource>(gateway.Menus);
        builder.Services.AddSingleton<IOfferLimitSource>(gateway.Limits);

        var app = builder.Build();
        app.MapLoyalty();
        gateway._app = app;
        await app.StartAsync(TestContext.Current.CancellationToken);
        gateway.Http.BaseAddress = new Uri(app.Urls.Single());
        return gateway;
    }

    public async Task<(int Status, string Body)> SendAsync(string type, string body, Action<HttpRequestMessage>? change = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/toast/loyalty")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        request.Headers.TryAddWithoutValidation("Authorization", ApiKey);
        request.Headers.Add("Toast-Restaurant-External-ID", Restaurant);
        request.Headers.Add("Toast-Transaction-GUID", "22222222-2222-2222-2222-222222222222");
        request.Headers.Add("Toast-Transaction-Type", type);
        change?.Invoke(request);

        using var response = await Http.SendAsync(request, TestContext.Current.CancellationToken);
        return ((int)response.StatusCode, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    public Task<(int Status, string Body)> InquireAsync(string identifier, Action<HttpRequestMessage>? change = null) =>
        SendAsync(
            "LOYALTY_INQUIRE",
            "{\"toastTransactionType\":\"LOYALTY_INQUIRE\",\"checkTransactionInformation\":{\"loyaltyIdentifier\":\"" + identifier + "\",\"check\":{\"selections\":[]}}}",
            change);

    public void Emit(LogEvent logEvent)
    {
        using var writer = new StringWriter();
        new CompactJsonFormatter().Format(logEvent, writer);
        lock (_logs)
        {
            _logs.AppendLine(writer.ToString()).AppendLine(logEvent.RenderMessage(System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    public async ValueTask DisposeAsync()
    {
        Http.Dispose();
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }
}
