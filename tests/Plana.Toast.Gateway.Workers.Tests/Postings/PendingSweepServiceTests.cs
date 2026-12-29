using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Ledger;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Tests.Shared;
using Plana.Toast.Gateway.Workers.Postings;

namespace Plana.Toast.Gateway.Workers.Tests.Postings;

public sealed class PendingSweepServiceTests
{
    private const string System = "FAKE";

    private readonly InMemoryLedgerStore _ledger = new();
    private readonly InMemoryValuePosting _postings = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Run_ResolvesAnOldPendingEntry()
    {
        var entry = await PendingAsync();

        var result = await Service(new OneProperty()).RunOnceAsync(Ct);

        Assert.Equal([entry.Id], result!.NotPosted);
        Assert.Equal(LedgerEntryStatus.Failed, Assert.Single(_ledger.Entries).Status);
    }

    [Fact]
    public async Task FailedRun_IsLogged_AndDoesNotStopTheService()
    {
        await PendingAsync();

        var result = await Service(new OneProperty { Throws = true }).RunOnceAsync(Ct);

        Assert.Null(result);
        Assert.Equal(LedgerEntryStatus.Pending, Assert.Single(_ledger.Entries).Status);
    }

    [Fact]
    public async Task Disabled_LooksUpNothing()
    {
        await PendingAsync();
        using var service = Service(new OneProperty(), enabled: false);

        await service.StartAsync(Ct);
        await service.ExecuteTask!;

        Assert.Equal(LedgerEntryStatus.Pending, Assert.Single(_ledger.Entries).Status);
    }

    [Theory]
    [InlineData("PendingSweep:Interval", "00:00:01")]
    [InlineData("PendingSweep:GracePeriod", "00:00:05")]
    [InlineData("PendingSweep:BatchSize", "0")]
    public void InvalidOptions_AreRefusedAtStartup(string key, string value)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(
            new ConfigurationBuilder().AddInMemoryCollection([new(key, value)]).Build());
        services.AddPendingSweep();
        using var provider = services.BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<PendingSweepOptions>>().Value);
    }

    private PendingSweepService Service(OneProperty properties, bool enabled = true)
    {
        var later = new Later();
        var services = new ServiceCollection();
        services.AddSingleton<ILedgerStore>(_ledger);
        services.AddSingleton<IPropertySettingsProvider>(properties);
        services.AddSingleton<IPlayerSystemResolver>(new Resolver(_postings));
        services.AddSingleton<TimeProvider>(later);
        services.AddScoped<PendingPostingSweeper>();
        var provider = services.BuildServiceProvider();
        return new PendingSweepService(
            provider.GetRequiredService<IServiceScopeFactory>(),
            Options.Create(new PendingSweepOptions { Enabled = enabled }),
            later,
            NullLogger<PendingSweepService>.Instance);
    }

    private async Task<LedgerEntry> PendingAsync() => (await _ledger.AddEntryAsync(new NewLedgerEntry
    {
        PropertyId = "nash",
        EntryType = LedgerEntryType.Debit,
        ValueKind = LedgerValueKind.Comps,
        Origin = LedgerEntryOrigin.Toast,
        Status = LedgerEntryStatus.Pending,
        Player = new PlayerRef(System, "900000601"),
        ProviderAccountId = "17",
        IdempotencyKey = PostingIds.NewDebit(),
        Amount = Money.FromDollars(45m),
        CreatedBy = "API",
    }, Ct)).Value;

    /// <summary>Ten minutes from now, so every entry made by the test is past the grace period.</summary>
    private sealed class Later : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UtcNow.AddMinutes(10);
    }

    private sealed class Resolver(IValuePosting posting) : IPlayerSystemResolver
    {
        public IPlayerLookup GetLookup(string playerSystem) => throw new NotSupportedException();

        public IValuePosting GetPosting(string playerSystem) => posting;
    }

    private sealed class OneProperty : IPropertySettingsProvider
    {
        public bool Throws { get; init; }

        public ValueTask<PropertySettings?> FindByRestaurantAsync(string restaurantExternalId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public ValueTask<IReadOnlyList<RestaurantSettings>> ListRestaurantsAsync(CancellationToken cancellationToken) =>
            Throws
                ? throw new InvalidOperationException("Database down.")
                : ValueTask.FromResult<IReadOnlyList<RestaurantSettings>>([new("R1", new PropertySettings
                {
                    Id = "nash",
                    PlayerSystem = System,
                    KeyedAccountNumberAllowed = false,
                    PointsAccountType = "1",
                    CompsAccountType = "2",
                    DebitTransactionType = "5",
                    PointsEligibleTag = "Points eligible",
                    CompsEligibleTag = "Comp eligible",
                    BalanceDisplayTemplate = "{Comp}",
                })]);
    }
}
