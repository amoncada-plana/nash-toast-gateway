using System.Net;

using Microsoft.Extensions.DependencyInjection;

using Plana.Toast.Gateway.Application.Ports.Menus;

namespace Plana.Toast.Gateway.Infrastructure.Tests.Toast;

/// <summary>The Toast menus client through its real registration (login, bearer, resilience), against a stub (T-58, T-59).</summary>
public sealed class ToastMenusClientTests
{
    private const string Restaurant = "fd9b342c-9986-4c5e-978f-7c2ec9184479";
    private const string Login = "/authentication/v1/authentication/login";
    private const string Menus = "/menus/v2/menus";
    private const string Metadata = "/menus/v2/metadata";

    private const string NestedMenu = """
        {
          "restaurantGuid": "fd9b342c-9986-4c5e-978f-7c2ec9184479",
          "lastUpdated": "2026-12-20T10:00:00.000+0000",
          "restaurantTimeZone": "America/Chicago",
          "menus": [
            {
              "guid": "m1", "name": "Dinner",
              "menuGroups": [
                {
                  "guid": "g-mains", "name": "Mains", "itemTags": [ { "name": "Comp eligible", "guid": "t1" } ],
                  "menuItems": [
                    { "guid": "i-steak", "name": "Steak", "itemTags": [ { "name": "Points eligible", "guid": "t2" } ] },
                    { "name": "No guid" }
                  ],
                  "menuGroups": [
                    {
                      "guid": "g-sides", "name": "Sides",
                      "menuItems": [ { "guid": "i-fries", "name": "Fries", "itemTags": [] } ]
                    }
                  ]
                },
                {
                  "guid": "g-wine", "name": "Wine",
                  "menuItems": [ { "guid": "i-steak", "name": "Steak", "itemTags": null } ]
                }
              ]
            }
          ]
        }
        """;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Menu_LogsInOnce_SendsBearerAndRestaurant_AndFlattensNestedGroups()
    {
        var toast = new ToastStub().OnLogin().On(Menus, HttpStatusCode.OK, NestedMenu);
        var client = Create(toast);

        var menu = (await client.GetMenuAsync(Restaurant, Ct)).Value;
        await client.GetMenuAsync(Restaurant, Ct);

        Assert.Equal(1, toast.Count(Login));
        var login = toast.Requests.Single(r => r.Path == Login);
        Assert.Contains("\"clientId\":\"test-id\"", login.Body, StringComparison.Ordinal);
        Assert.Contains("\"userAccessType\":\"TOAST_MACHINE_CLIENT\"", login.Body, StringComparison.Ordinal);
        Assert.All(toast.Requests.Where(r => r.Path == Menus), r =>
        {
            Assert.Equal("Bearer tok-1", r.Authorization);
            Assert.Equal(Restaurant, r.Restaurant);
        });

        Assert.Equal("2026-12-20T10:00:00.000+0000", menu.LastUpdated);
        Assert.Equal(3, menu.Items.Count); // the item without a GUID cannot be matched
        Assert.Equal(["Comp eligible", "Points eligible"], Find(menu, "i-steak", "g-mains").Tags);
        Assert.Equal(["Comp eligible"], Find(menu, "i-fries", "g-sides").Tags); // inherited from the parent group
        Assert.Empty(Find(menu, "i-steak", "g-wine").Tags); // same item, other group, no tags
    }

    [Fact]
    public async Task Metadata_ReturnsLastUpdated()
    {
        var toast = new ToastStub().OnLogin()
            .On(Metadata, HttpStatusCode.OK, """{"restaurantGuid":"x","lastUpdated":"2026-12-20T10:00:00.000+0000"}""");

        var result = await Create(toast).GetLastUpdatedAsync(Restaurant, Ct);

        Assert.Equal("2026-12-20T10:00:00.000+0000", result.Value);
        Assert.Equal(Restaurant, toast.Requests.Single(r => r.Path == Metadata).Restaurant);
    }

    [Fact]
    public async Task NoPublishedMenu_IsNotPublished()
    {
        var toast = new ToastStub().OnLogin().On(Menus, HttpStatusCode.NotFound);

        var result = await Create(toast).GetMenuAsync(Restaurant, Ct);

        Assert.Equal(MenuErrors.NotPublished.Code, result.Error.Code);
    }

    [Fact]
    public async Task MetadataNotFound_IsNotAssumedToMeanAnything_ItIsUnavailable()
    {
        var toast = new ToastStub().OnLogin().On(Metadata, HttpStatusCode.NotFound); // only 200 is documented

        var result = await Create(toast).GetLastUpdatedAsync(Restaurant, Ct);

        Assert.Equal(MenuErrors.Unavailable.Code, result.Error.Code);
    }

    [Fact]
    public async Task LoginRefused_IsUnavailable_AndMenusAreNotCalled()
    {
        var toast = new ToastStub().On(Login, HttpStatusCode.Unauthorized, """{"status":401,"message":"no"}""");

        var result = await Create(toast).GetMenuAsync(Restaurant, Ct);

        Assert.Equal(MenuErrors.Unavailable.Code, result.Error.Code);
        Assert.Equal(0, toast.Count(Menus));
        Assert.DoesNotContain("test-secret", result.Error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RefusedToken_IsDropped_SoTheNextCallLogsInAgain()
    {
        var toast = new ToastStub().OnLogin("tok-1").OnLogin("tok-2")
            .On(Menus, HttpStatusCode.Unauthorized).On(Menus, HttpStatusCode.OK, NestedMenu);
        var client = Create(toast);

        var first = await client.GetMenuAsync(Restaurant, Ct);
        var second = await client.GetMenuAsync(Restaurant, Ct);

        Assert.Equal(MenuErrors.Unavailable.Code, first.Error.Code);
        Assert.True(second.IsSuccess);
        Assert.Equal(2, toast.Count(Login));
        Assert.Equal("Bearer tok-2", toast.Requests.Last(r => r.Path == Menus).Authorization);
    }

    [Fact]
    public async Task BodyThatIsNotJson_IsInvalidResponse()
    {
        var toast = new ToastStub().OnLogin().On(Menus, HttpStatusCode.OK, "<html>oops</html>");

        var result = await Create(toast).GetMenuAsync(Restaurant, Ct);

        Assert.Equal(MenuErrors.InvalidResponse.Code, result.Error.Code);
    }

    [Fact]
    public async Task Outage_IsRetried_ThenUnavailable()
    {
        var toast = new ToastStub().OnLogin().On(Menus, HttpStatusCode.ServiceUnavailable);

        var result = await Create(toast).GetMenuAsync(Restaurant, Ct);

        Assert.Equal(MenuErrors.Unavailable.Code, result.Error.Code);
        Assert.Equal(3, toast.Count(Menus)); // first try + 2 retries
    }

    private static MenuItemTags Find(ToastMenu menu, string item, string group) =>
        menu.Items.Single(i => i.Key == new MenuItemKey(item, group));

    private static IToastMenuSource Create(ToastStub toast)
    {
        var services = new ServiceCollection();
        services.AddToastApi().Configure(o =>
        {
            o.BaseUrl = new Uri("https://toast.test/");
            o.ClientId = "test-id";
            o.ClientSecret = "test-secret";
        });
        services.ConfigureHttpClientDefaults(b => b.ConfigurePrimaryHttpMessageHandler(() => toast));
        return services.BuildServiceProvider().GetRequiredService<IToastMenuSource>();
    }
}
