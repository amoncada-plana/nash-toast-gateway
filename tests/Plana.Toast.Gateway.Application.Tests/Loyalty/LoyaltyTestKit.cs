using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Ledger;
using Plana.Toast.Gateway.Application.Loyalty;
using Plana.Toast.Gateway.Application.Players;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;
using Plana.Toast.Gateway.Tests.Shared;

namespace Plana.Toast.Gateway.Application.Tests.Loyalty;

/// <summary>Loyalty handlers on the in-memory player system, with readable (not opaque) tokens.</summary>
internal sealed class LoyaltyTestKit : IPlayerSystemResolver, IPlayerTokenService
{
    public const string Card = "123456789012345678";
    public const string TransactionGuid = "22222222-2222-2222-2222-222222222222";
    public const string RestaurantExternalId = "fd9b342c-9986-4c5e-978f-7c2ec9184479";

    private readonly LoyaltyDispatcher _dispatcher;

    public LoyaltyTestKit(PlayerSnapshot? player = null, ILoyaltyOfferProvider? offers = null)
        : this(player, _ => offers ?? new NoLoyaltyOffers())
    {
    }

    /// <summary>For offers that read the kit's own player system, e.g. through <c>ConfiguredOfferLimits</c>.</summary>
    public LoyaltyTestKit(PlayerSnapshot? player, Func<IPlayerSystemResolver, ILoyaltyOfferProvider> makeOffers)
    {
        ArgumentNullException.ThrowIfNull(makeOffers);
        Players.Add(Card, player ?? InMemoryPlayerLookup.Player(), printedNumber: "5550001");
        var identification = new PlayerIdentification(this, this, new DigitsCardValueParser());
        var offers = makeOffers(this);
        _dispatcher = new LoyaltyDispatcher(
        [
            new LoyaltyInquireHandler(identification, this, offers),
            new LoyaltySearchHandler(this, this),
            new LoyaltyRedeemHandler(Locks, new ToastReplayGuard(Ledger, new Sha256IdentifierHasher()), Ledger, identification, offers, this),
            new LoyaltyReverseHandler(),
            new LoyaltyAccrueHandler(),
            new LoyaltySignupHandler(),
        ]);
    }

    public InMemoryPlayerLookup Players { get; } = new();

    public PropertySettings Property { get; set; } = new()
    {
        Id = "nash",
        PlayerSystem = InMemoryPlayerLookup.SystemKey,
        KeyedAccountNumberAllowed = false,
        PointsAccountType = "1",
        CompsAccountType = "2",
        DebitTransactionType = "5",
        PointsEligibleTag = "Points eligible",
        CompsEligibleTag = "Comp eligible",
        BalanceDisplayTemplate = "Comp {Comp} · Points {Points} (≈ {PointsAsDollars})",
    };

    public Task<Result<LoyaltyTransactionResponse>> SendAsync(LoyaltyTransactionType type, LoyaltyTransaction? transaction = null) =>
        _dispatcher.DispatchAsync(
            type, new LoyaltyRequest(Property, RestaurantExternalId, NextTransactionGuid, transaction ?? new LoyaltyTransaction()), TestContext.Current.CancellationToken);

    public Task<Result<LoyaltyTransactionResponse>> InquireAsync(string? identifier, params Redemption[] redemptions) =>
        SendAsync(LoyaltyTransactionType.LoyaltyInquire, new LoyaltyTransaction
        {
            CheckTransactionInformation = new TransactionInformationCheck { LoyaltyIdentifier = identifier, Redemptions = redemptions },
        });

    public Task<Result<LoyaltyTransactionResponse>> SearchAsync(string lastName) =>
        SendAsync(LoyaltyTransactionType.LoyaltySearch, new LoyaltyTransaction
        {
            SearchTransactionInformation = new TransactionInformationSearch { SearchCriteria = new AccountSearchCriteria { LastName = lastName } },
        });

    public InMemoryValuePosting Postings { get; } = new();

    public InMemoryLedgerStore Ledger { get; } = new();

    public InMemoryCheckLock Locks { get; } = new();

    /// <summary>Toast-Transaction-GUID of the next request.</summary>
    public string NextTransactionGuid { get; set; } = TransactionGuid;

    IPlayerLookup IPlayerSystemResolver.GetLookup(string playerSystem) => Players;

    IValuePosting IPlayerSystemResolver.GetPosting(string playerSystem) => Postings;

    bool IPlayerTokenService.IsToken(string value) => value.StartsWith("pt.", StringComparison.Ordinal);

    string IPlayerTokenService.Protect(PlayerToken token) =>
        $"pt.{token.PropertyId}.{token.Player.PlayerSystem}.{token.Player.PlayerKey}.{token.Method}";

    PlayerToken? IPlayerTokenService.Unprotect(string value) =>
        value.Split('.') is ["pt", var property, var system, var key, var method]
            ? new PlayerToken(property, new PlayerRef(system, key), Enum.Parse<PlayerLookupMethod>(method))
            : null;
}
