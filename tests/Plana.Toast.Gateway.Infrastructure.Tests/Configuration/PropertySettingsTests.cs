using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Infrastructure.Configuration;

namespace Plana.Toast.Gateway.Infrastructure.Tests.Configuration;

public sealed class PropertySettingsTests
{
    [Fact]
    public async Task Restaurant_IsRoutedToItsProperty()
    {
        var provider = Create(o =>
        {
            o.Properties["nash"] = Entry("R1", "R2");
            var kentucky = Entry("R3");
            kentucky.KeyedAccountNumberAllowed = true;
            o.Properties["kentucky"] = kentucky;
        });

        Assert.Equal("nash", (await FindAsync(provider, "R2"))?.Id);
        Assert.Equal("nash", (await FindAsync(provider, "r1"))?.Id);
        Assert.True((await FindAsync(provider, "R3"))?.KeyedAccountNumberAllowed);
        Assert.Null(await FindAsync(provider, "unknown"));
    }

    public static TheoryData<string, Action<PropertyEntry>> Mistakes => new()
    {
        { "PlayerSystem", e => e.PlayerSystem = null },
        { "PlayerSystem", e => e.PlayerSystem = "NOPE" },
        { "RestaurantExternalIds", e => e.RestaurantExternalIds.Clear() },
        { "RestaurantExternalIds", e => e.RestaurantExternalIds.Add("R1") },
        { "KeyedAccountNumberAllowed", e => e.KeyedAccountNumberAllowed = null },
        { "PointsAccountType", e => e.PointsAccountType = " " },
        { "CompsAccountType", e => e.CompsAccountType = null },
        { "DebitTransactionType", e => e.DebitTransactionType = "" },
        { "PointsEligibleTag", e => e.PointsEligibleTag = " " },
        { "CompsEligibleTag", e => e.CompsEligibleTag = null },
        { "BalanceDisplayTemplate", e => e.BalanceDisplayTemplate = "{Nope}" },
        { "PromoAccountType", e => e.BalanceDisplayTemplate = "{Promo}" },
    };

    [Theory]
    [MemberData(nameof(Mistakes), DisableDiscoveryEnumeration = true)]
    public void MissingOrInvalidSetting_StopsTheHost_AndNamesTheSetting(string field, Action<PropertyEntry> breakIt)
    {
        var entry = Entry("R1");
        breakIt(entry);

        var ex = Assert.Throws<OptionsValidationException>(() => Create(o => o.Properties["nash"] = entry));

        Assert.Contains($"Properties:nash:{field}", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ListRestaurants_ReturnsEveryRestaurantWithItsProperty_AndTrimmedTagNames()
    {
        var entry = Entry("R2", "R1");
        entry.PointsEligibleTag = "  Points eligible ";
        var provider = Create(o => o.Properties["nash"] = entry);

        var restaurants = await provider.ListRestaurantsAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["R1", "R2"], restaurants.Select(r => r.RestaurantExternalId));
        Assert.All(restaurants, r => Assert.Equal("nash", r.Property.Id));
        Assert.Equal("Points eligible", restaurants[0].Property.PointsEligibleTag);
    }

    [Fact]
    public void NoProperties_StopsTheHost() => Assert.Throws<OptionsValidationException>(() => Create(_ => { }));

    private static PropertyEntry Entry(params string[] restaurants)
    {
        var entry = new PropertyEntry
        {
            PlayerSystem = "FAKE",
            KeyedAccountNumberAllowed = false,
            PointsAccountType = "1",
            CompsAccountType = "2",
            DebitTransactionType = "5",
            PointsEligibleTag = "Points eligible",
            CompsEligibleTag = "Comp eligible",
            BalanceDisplayTemplate = "{Comp}",
        };
        foreach (var restaurant in restaurants)
        {
            entry.RestaurantExternalIds.Add(restaurant);
        }

        return entry;
    }

    [Fact]
    public void PlayerSystemWithoutPostingAdapter_StopsTheHost()
    {
        var entry = Entry("R1");
        entry.PlayerSystem = "LOOKUPONLY";

        var ex = Assert.Throws<OptionsValidationException>(() => Create(o => o.Properties["nash"] = entry));

        Assert.Contains("Properties:nash:PlayerSystem", ex.Message, StringComparison.Ordinal);
    }

    private static IPropertySettingsProvider Create(Action<PropertiesOptions> configure)
    {
        var services = new ServiceCollection();
        services.AddKeyedSingleton<IPlayerLookup, NoLookup>("FAKE");
        services.AddKeyedSingleton<IValuePosting, NoPosting>("FAKE");
        services.AddKeyedSingleton<IPlayerLookup, NoLookup>("LOOKUPONLY");
        services.AddPropertySettings().Configure(configure);
        return services.BuildServiceProvider().GetRequiredService<IPropertySettingsProvider>();
    }

    private static ValueTask<PropertySettings?> FindAsync(IPropertySettingsProvider provider, string restaurant) =>
        provider.FindByRestaurantAsync(restaurant, TestContext.Current.CancellationToken);

    private sealed class NoPosting : IValuePosting
    {
        public Task<Result<Posting>> DebitAsync(PostingRequest request, PropertySettings property, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<Result<PostingLookup>> FindPostingAsync(PostingReference reference, PropertySettings property, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class NoLookup : IPlayerLookup
    {
        public Task<Result<PlayerSnapshot>> FindByCardAsync(string cardValue, PropertySettings property, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<Result<PlayerSnapshot>> FindByPrintedNumberAsync(string printedNumber, PropertySettings property, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<Result<PlayerSnapshot>> GetAsync(PlayerRef player, PropertySettings property, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<Result<IReadOnlyList<PlayerSummary>>> SearchAsync(PlayerSearchCriteria criteria, PropertySettings property, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
