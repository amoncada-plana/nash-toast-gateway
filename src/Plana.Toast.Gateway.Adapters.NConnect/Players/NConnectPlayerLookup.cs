using Microsoft.Extensions.Logging;

using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Adapters.NConnect.Players;

/// <summary>
/// Player lookup through nConnect (D-18). A card lookup is one search, then profile + balances, stops and cards in
/// parallel (O-08).
/// </summary>
internal sealed partial class NConnectPlayerLookup(
    NConnectClient client, NConnectSettingsCache settings, TimeProvider timeProvider, ILogger<NConnectPlayerLookup> logger) : IPlayerLookup
{
    /// <summary>System key of the adapter (D-18 §4).</summary>
    public const string SystemKey = "NCONNECT";

    /// <summary>
    /// More matches than this is refused. It also catches nConnect ignoring a search and returning every player (O-38).
    /// The PDF gives 100 as the default page size (N-06).
    /// </summary>
    internal const int MaxSearchMatches = 100;

    public Task<Result<PlayerSnapshot>> FindByCardAsync(
        string cardValue, PropertySettings property, CancellationToken cancellationToken) =>
        FindOneAsync(NConnectSearchFields.CardSwipe, cardValue, swipedCard: cardValue, property, cancellationToken);

    // The card cannot be told from the printed number (no such field on PlayerCard), so its state is not checked (O-52).
    public Task<Result<PlayerSnapshot>> FindByPrintedNumberAsync(
        string printedNumber, PropertySettings property, CancellationToken cancellationToken) =>
        FindOneAsync(NConnectSearchFields.PrintedNumber, printedNumber, swipedCard: null, property, cancellationToken);

    public Task<Result<PlayerSnapshot>> GetAsync(
        PlayerRef player, PropertySettings property, CancellationToken cancellationToken) =>
        ReadAsync(player.PlayerKey, swipedCard: null, property, cancellationToken);

    public async Task<Result<IReadOnlyList<PlayerSummary>>> SearchAsync(
        PlayerSearchCriteria criteria, PropertySettings property, CancellationToken cancellationToken)
    {
        var terms = new List<KeyValuePair<string, string>>(4);
        Add(NConnectSearchFields.FirstName, criteria.FirstName);
        Add(NConnectSearchFields.LastName, criteria.LastName);
        Add(NConnectSearchFields.Phone, criteria.Phone);
        Add(NConnectSearchFields.Email, criteria.Email);

        // ',' and '=' separate search terms; a value with one of them could add or change a search field.
        if (terms.Count == 0 || terms.Exists(t => t.Value.AsSpan().IndexOfAny(',', '=') >= 0))
        {
            return Result<IReadOnlyList<PlayerSummary>>.Failure(PlayerErrors.NotFound);
        }

        var page = await client.SearchAsync(terms, cancellationToken).ConfigureAwait(false);
        if (page.Outcome == NConnectOutcome.Unavailable)
        {
            return Result<IReadOnlyList<PlayerSummary>>.Failure(PlayerErrors.SystemUnavailable);
        }

        var items = page.Value?.Items ?? [];
        if (items.Count > MaxSearchMatches)
        {
            LogTooManyMatches(logger, items.Count);
            return Result<IReadOnlyList<PlayerSummary>>.Failure(PlayerErrors.TooManyMatches);
        }

        PlayerSummary[] players =
        [
            .. items.Where(i => !string.IsNullOrEmpty(i.PlayerId)).Select(i => new PlayerSummary(
                new PlayerRef(SystemKey, i.PlayerId!), DisplayFirstName(i.PlayerProfile), i.PlayerProfile?.LastName1)),
        ];

        return players.Length == 0
            ? Result<IReadOnlyList<PlayerSummary>>.Failure(PlayerErrors.NotFound)
            : Result<IReadOnlyList<PlayerSummary>>.Success(players);

        void Add(string field, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                terms.Add(new KeyValuePair<string, string>(field, value));
            }
        }
    }

    private async Task<Result<PlayerSnapshot>> FindOneAsync(
        string field, string value, string? swipedCard, PropertySettings property, CancellationToken cancellationToken)
    {
        var page = await client.SearchAsync([new(field, value)], cancellationToken).ConfigureAwait(false);
        if (page.Outcome == NConnectOutcome.Unavailable)
        {
            return Failure(PlayerErrors.SystemUnavailable);
        }

        var items = page.Value?.Items ?? [];
        if (items.Count > 1)
        {
            LogTooManyMatches(logger, items.Count);
            return Failure(PlayerErrors.Ambiguous);
        }

        return items.Count == 1 && items[0].PlayerId is { Length: > 0 } playerId
            ? await ReadAsync(playerId, swipedCard, property, cancellationToken).ConfigureAwait(false)
            : Failure(PlayerErrors.NotFound);
    }

    private async Task<Result<PlayerSnapshot>> ReadAsync(
        string playerId, string? swipedCard, PropertySettings property, CancellationToken cancellationToken)
    {
        var playerTask = client.GetPlayerAsync(playerId, cancellationToken);
        var stopsTask = client.GetStopsAsync(playerId, cancellationToken);
        var cardsTask = swipedCard is null ? null : client.GetCardsAsync(playerId, cancellationToken);

        await Task.WhenAll(cardsTask is null ? [playerTask, stopsTask] : [playerTask, stopsTask, cardsTask]).ConfigureAwait(false);

        var player = await playerTask.ConfigureAwait(false);
        var stops = await stopsTask.ConfigureAwait(false);

        if (player.Outcome == NConnectOutcome.NotFound)
        {
            return Failure(PlayerErrors.NotFound);
        }

        // Without stops or profile the player cannot be checked, so the lookup fails instead of skipping a check.
        if (player.Value?.PlayerProfile is not { } profile || stops.Outcome == NConnectOutcome.Unavailable)
        {
            return Failure(PlayerErrors.SystemUnavailable);
        }

        PlayerCardStatus? card = null;
        if (cardsTask is not null)
        {
            var cards = await cardsTask.ConfigureAwait(false);
            if (cards.Outcome == NConnectOutcome.Unavailable)
            {
                return Failure(PlayerErrors.SystemUnavailable);
            }

            // The search matched Track1 (V-8). No such card means it is no longer valid for this player.
            var swiped = cards.Value?.FirstOrDefault(c => string.Equals(c.Track1, swipedCard, StringComparison.Ordinal));
            if (swiped is null)
            {
                return Failure(PlayerErrors.CardInactive);
            }

            if (swiped.IdExpiry is not null && settings.TimeZone is null)
            {
                return Failure(PlayerErrors.SystemUnavailable);
            }

            card = new PlayerCardStatus(
                IsActive: swiped.IdActive is true,
                IsLost: swiped.IdLost is true,
                IsExpired: IsExpired(swiped.IdExpiry),
                IsPinProtected: swiped.PinProtected is true);
        }

        var balances = player.Value.PlayerAccountBalance;
        return Result<PlayerSnapshot>.Success(new PlayerSnapshot
        {
            Player = new PlayerRef(SystemKey, playerId),
            FirstName = DisplayFirstName(profile),
            LastName = profile.LastName1,
            IsActive = profile.PlayerActive is true,
            IsBarred = stops.Value is { Length: > 0 },
            IsPrivate = profile.PlayerPrivacy is true,
            IsPinProtected = profile.PinProtected is true,
            Card = card,
            Points = FindAccount(balances, property.PointsAccountType),
            Comps = FindAccount(balances, property.CompsAccountType),
            Promo = FindAccount(balances, property.PromoAccountType),
            PointsPerDollar = settings.PointsPerDollar,
        });
    }

    // Compared with the calendar date in the nConnect server zone: the gaming-day boundary is not confirmed (O-37).
    private bool IsExpired(DateTime? expiry) =>
        expiry is { } date && settings.TimeZone is { } zone
        && date.Date < TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), zone).Date;

    private static PlayerAccountBalance? FindAccount(NConnectAccountBalances? balances, string? accountType)
    {
        if (accountType is null || balances?.PlayerAccount?.FirstOrDefault(a => a.AccountType == accountType) is not { } account)
        {
            return null;
        }

        var balance = balances.PlayerBalance?.FirstOrDefault(b => b.AccountId == account.AccountId);
        return new PlayerAccountBalance(
            balance?.AccountBalance ?? 0m,
            IsFrozen: balance?.AccountFrozen is true || balance?.AccountFrozenDate is not null,
            IsPinProtected: account.PinProtected is true)
        {
            AccountKey = string.IsNullOrEmpty(account.AccountId) ? null : account.AccountId,
        };
    }

    private static string? DisplayFirstName(NConnectPlayerProfile? profile) =>
        string.IsNullOrWhiteSpace(profile?.PreferredName) ? profile?.FirstName : profile.PreferredName;

    private static Result<PlayerSnapshot> Failure(Error error) => Result<PlayerSnapshot>.Failure(error);

    [LoggerMessage(EventId = 1220, Level = LogLevel.Warning, Message = "nConnect player search returned {Count} matches; refused.")]
    private static partial void LogTooManyMatches(ILogger logger, int count);
}
