using System.Text.Json;
using System.Text.Json.Nodes;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Plana.Toast.Gateway.Adapters.NConnect.Auth;
using Plana.Toast.Gateway.Adapters.NConnect.Players;
using Plana.Toast.Gateway.Adapters.NConnect.Postings;
using Plana.Toast.Gateway.Adapters.NConnect.Tests.Auth;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

using WireMock;
using WireMock.Matchers;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using WireMock.Types;
using WireMock.Util;

namespace Plana.Toast.Gateway.Adapters.NConnect.Tests.Players;

/// <summary>
/// nConnect on WireMock (P1.3.12), with the response shapes captured in docs/nconnect/samples and invented values. The
/// adapter under test is the one AddNConnectAdapter registers, pointed at the simulator; only the token is preset.
/// </summary>
internal sealed class NConnectSimulator : IDisposable
{
    public const string PlayerId = "900000601";
    public const string Card = "123456789012345678";
    public const string BasePath = "/ATI.nConnectOasis/api/v1/";

    public static readonly DateTimeOffset Now = new(2026, 12, 15, 20, 0, 0, TimeSpan.Zero);

    private readonly WireMockServer _server = WireMockServer.Start();
    private readonly ServiceProvider _services;

    private readonly Dictionary<string, string> _postedByExternalId = new(StringComparer.Ordinal);
    private int _nextTransactionId = 278_705;

    public NConnectSimulator(TimeSpan? attemptTimeout = null, TimeSpan? postingTimeout = null)
    {
        var services = new ServiceCollection();
        services.AddLogging(l => l.AddProvider(Logs).SetMinimumLevel(LogLevel.Trace));
        services.AddSingleton<TimeProvider>(new ManualClock(Now));
        services.AddNConnectAdapter().Configure(o =>
        {
            o.BaseUrl = new Uri("https://nconnect.example.test/");
            o.TokenEndpoint = new Uri("https://ids.example.test/token");
            o.ClientId = o.ClientSecret = o.Username = o.Password = o.Scope = "test";
            o.RequestTimeout = attemptTimeout ?? TimeSpan.FromSeconds(2);
            o.PostingTimeout = postingTimeout ?? TimeSpan.FromSeconds(2);
        });

        // Options require https; the simulator speaks http, so only the base address is replaced.
        services.AddHttpClient<NConnectClient>(http => http.BaseAddress = new Uri(_server.Url! + BasePath));
        services.AddHttpClient<NConnectPostingClient>(http => http.BaseAddress = new Uri(_server.Url! + BasePath));
        _services = services.BuildServiceProvider();

        _services.GetRequiredService<NConnectTokenCache>().Set(new NConnectAccessToken("test-token", Now.AddHours(1)));
        Settings = _services.GetRequiredService<NConnectSettingsCache>();
        Settings.PointsPerDollar = 100;
        Settings.TimeZone = TimeZoneInfo.FindSystemTimeZoneById("Pacific Standard Time");
        Settings.GamingDayRollover = TimeSpan.FromHours(3);
    }

    public RecordingLoggerProvider Logs { get; } = new();

    public NConnectSettingsCache Settings { get; }

    public IPlayerLookup Lookup => _services.GetRequiredKeyedService<IPlayerLookup>("NCONNECT");

    public NConnectClient Client => _services.GetRequiredService<NConnectClient>();

    public IValuePosting Postings => _services.GetRequiredKeyedService<IValuePosting>("NCONNECT");

    /// <summary>Request bodies of every transaction POST received, in order.</summary>
    public IReadOnlyList<string> PostedBodies =>
        [.. _server.LogEntries.Where(e => e.RequestMessage!.Method == "POST").Select(e => e.RequestMessage!.Body ?? "")];

    /// <summary>
    /// OASIS idempotent postings as captured in V-13 / V-14: 201 with the TransactionId in <c>Location</c>, 200 with the same
    /// id for a repeated ExternalTransactionId; the lookup returns an array, or 404 E20041 when nothing was posted.
    /// </summary>
    public NConnectSimulator WithOasisPostings()
    {
        _server
            .Given(Request.Create().WithPath(BasePath + $"PlayerInfo/{PlayerId}/Transactions").WithParam("isidempotent", "true").UsingPost())
            .AtPriority(5)
            .RespondWith(Response.Create().WithCallback(request =>
            {
                var externalId = JsonNode.Parse(request.Body!)!["ExternalTransactionId"]!.GetValue<string>();
                int status;
                string transactionId;
                lock (_postedByExternalId)
                {
                    status = _postedByExternalId.TryGetValue(externalId, out var earlier) ? 200 : 201;
                    transactionId = earlier ?? (_nextTransactionId++).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    _postedByExternalId[externalId] = transactionId;
                }

                return new ResponseMessage
                {
                    StatusCode = status,
                    Headers = new Dictionary<string, WireMockList<string>>
                    {
                        ["Content-Type"] = new("text/plain; charset=utf-8"),
                        ["Location"] = new($"https://nconnect.example.test/ati.nconnectoasis/api/v1/playerinfo/{PlayerId}/transactions/{transactionId}"),
                    },
                    BodyData = new BodyData { BodyAsString = "Transaction added.", DetectedBodyType = BodyType.String },
                };
            }));

        _server
            .Given(Request.Create().WithPath(new RegexMatcher($"^{BasePath}PlayerInfo/{PlayerId}/Accounts/[^/]+/Transactions/ExternalTransactions/[^/]+$")).UsingGet())
            .AtPriority(5)
            .RespondWith(Response.Create().WithCallback(request =>
            {
                var externalId = request.Path[(request.Path.LastIndexOf('/') + 1)..];
                string? transactionId;
                lock (_postedByExternalId)
                {
                    _postedByExternalId.TryGetValue(externalId, out transactionId);
                }

                var body = transactionId is null
                    ? new JsonObject { ["ErrorCode"] = "E20041", ["ErrorDescription"] = "text", ["AdditionalInformation"] = "" }.ToJsonString()
                    : new JsonArray(new JsonObject
                    {
                        ["AccountId"] = "17",
                        ["TransactionId"] = transactionId,
                        ["TransactionType"] = "5",
                        ["ExternalTransactionId"] = externalId,
                        ["Amount"] = -12.34m,
                        ["Comment"] = "Toast check 1042",
                        ["CreateDateTime"] = "2026-12-14T06:57:06.227",
                        ["UserId"] = "1409",
                        ["AccountName"] = "Comps",
                        ["AccountType"] = "2",
                    }).ToJsonString();

                return new ResponseMessage
                {
                    StatusCode = transactionId is null ? 404 : 200,
                    Headers = new Dictionary<string, WireMockList<string>> { ["Content-Type"] = new("application/json; charset=utf-8") },
                    BodyData = new BodyData { BodyAsString = body, DetectedBodyType = BodyType.String },
                };
            }));

        return this;
    }

    /// <summary>Answers every transaction POST with <paramref name="response"/>.</summary>
    public void Post(IResponseBuilder response, int priority = 1) => _server
        .Given(Request.Create().WithPath(BasePath + $"PlayerInfo/{PlayerId}/Transactions").UsingPost())
        .AtPriority(priority)
        .RespondWith(response);

    public static IResponseBuilder Text(int status, string? location = null)
    {
        var response = Response.Create().WithStatusCode(status).WithHeader("Content-Type", "text/plain; charset=utf-8").WithBody("Transaction added.");
        return location is null ? response : response.WithHeader("Location", location);
    }

    public static IResponseBuilder ErrorBody(int status, string code) => JsonResponse(
        status, new JsonObject { ["ErrorCode"] = code, ["ErrorDescription"] = "text", ["AdditionalInformation"] = "" });

    public T Service<T>()
        where T : notnull => _services.GetRequiredService<T>();

    public IReadOnlyList<string> RequestedUrls => [.. _server.LogEntries.Select(e => e.RequestMessage!.Url)];

    public IReadOnlyList<string?> AuthorizationHeaders =>
        [.. _server.LogEntries.Select(e => e.RequestMessage!.Headers?["Authorization"].FirstOrDefault())];

    public static JsonObject Player() => JsonNode.Parse($$"""
        {
          "PlayerID": "{{PlayerId}}",
          "PlayerProfile": { "FirstName": "Patricia", "LastName1": "Samplesurname", "PreferredName": "Pat", "RankName": "Evergreen",
            "RegisteredDateTime": "2026-11-12T00:00:00", "PlayerActive": true, "ExternalSystemId": null },
          "PlayerAccountBalance": {
            "PlayerAccount": [
              { "AccountId": "16", "AccountName": "Points", "AccountType": "1", "ExpirationDays": 0, "AccountActiveField": true },
              { "AccountId": "17", "AccountName": "Comps", "AccountType": "2", "ExpirationDays": 0, "AccountActiveField": true },
              { "AccountId": "81", "AccountName": "Promo", "AccountType": "4", "ExpirationDays": 0, "AccountActiveField": true } ],
            "PlayerBalance": [
              { "AccountId": "16", "AccountFrozenDate": null, "AccountBalance": 12500.0 },
              { "AccountId": "17", "AccountFrozenDate": null, "AccountBalance": 45.0 },
              { "AccountId": "81", "AccountFrozenDate": null, "AccountBalance": 5.0000 } ]
          }
        }
        """)!.AsObject();

    public static JsonObject CardRecord() => JsonNode.Parse($$"""
        { "IdReaderType": "0", "IdNumber": "ABCDEF0123", "IdEncoding": "", "IdCreatedDateTime": "2026-11-12T15:38:17.793", "IdActive": true, "Track1": "{{Card}}" }
        """)!.AsObject();

    /// <summary>One good player, found by card, printed number 5550001 and last name; every other search finds nobody.</summary>
    public NConnectSimulator WithPlayer(JsonObject? player = null, JsonObject? card = null)
    {
        Error("PlayerInfo", 404, "E20040", priority: 100);
        foreach (var search in (string[])[$"CardSwipe={Card}", "IdPrintedOnCard=5550001", "LastName=Samplesurname"])
        {
            Search(search, Page(1));
        }

        Json($"PlayerInfo/{PlayerId}", player ?? Player());
        Json($"PlayerInfo/{PlayerId}/Card", new JsonArray(card ?? CardRecord()));
        Error($"PlayerInfo/{PlayerId}/PlayerStop", 404, "E20041");
        return this;
    }

    public static JsonObject Page(int count)
    {
        var items = new JsonArray();
        for (var i = 0; i < count; i++)
        {
            var item = Player();
            item.Remove("PlayerAccountBalance");
            items.Add(item);
        }

        return new JsonObject { ["Items"] = items };
    }

    public void Search(string search, JsonNode body) => _server
        .Given(Request.Create().WithPath(BasePath + "PlayerInfo").WithParam("$search", search).UsingGet())
        .AtPriority(1)
        .RespondWith(JsonResponse(200, body));

    /// <summary>A page of account transactions for the given <c>$skip</c> (V-14 paging).</summary>
    public void TransactionPage(string path, string skip, JsonNode body) => _server
        .Given(Request.Create().WithPath(BasePath + path).WithParam("$skip", skip).UsingGet())
        .AtPriority(1)
        .RespondWith(JsonResponse(200, body));

    public void Json(string path, JsonNode body, int status = 200) => Respond(path, JsonResponse(status, body));

    public void Error(string path, int status, string code, int priority = 10) => Respond(
        path, JsonResponse(status, new JsonObject { ["ErrorCode"] = code, ["ErrorDescription"] = "text", ["AdditionalInformation"] = "" }), priority);

    public void Respond(string path, IResponseBuilder response, int priority = 5) => _server
        .Given(Request.Create().WithPath(BasePath + path).UsingGet()).AtPriority(priority).RespondWith(response);

    public void Dispose()
    {
        _services.Dispose();
        _server.Dispose();
    }

    private static IResponseBuilder JsonResponse(int status, JsonNode body) => Response.Create()
        .WithStatusCode(status)
        .WithHeader("Content-Type", "application/json; charset=utf-8")
        .WithBody(body.ToJsonString(new JsonSerializerOptions()));
}
