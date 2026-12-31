using Microsoft.Extensions.Logging;

using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Ledger;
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

    /// <summary>Most transaction pages read for one day's spending; more fails rather than overrun the time budget (O-08).</summary>
    internal const int MaxTransactionPages = 10;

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

    /// <summary>
    /// What the player took from the account this gaming day (D-49): the sum of every withdrawal posted since the gaming day
    /// started (<c>TimeRollover</c> in <c>Server.TimeZone</c>), whoever posted it, less the gateway's own credits that return
    /// one of those withdrawals. The list is newest first, so reading stops at the first row of an earlier day.
    /// </summary>
    public async Task<Result<decimal>> GetSpentTodayAsync(
        PlayerRef player, string accountKey, PropertySettings property, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(player);

        if (settings.GamingDayStart(timeProvider.GetUtcNow()) is not { } dayStart)
        {
            return Result<decimal>.Failure(PlayerErrors.SystemUnavailable);
        }

        var spent = 0m;
        var debits = new HashSet<string>(StringComparer.Ordinal);
        var credits = new List<(string DebitKey, decimal Amount)>();
        string? skip = null;
        for (var pageNumber = 0; pageNumber < MaxTransactionPages; pageNumber++)
        {
            var page = await client.ListTransactionsAsync(player.PlayerKey, accountKey, skip, cancellationToken).ConfigureAwait(false);
            if (page.Outcome == NConnectOutcome.NotFound)
            {
                return Result<decimal>.Success(Total());
            }

            if (page.Outcome == NConnectOutcome.Unavailable)
            {
                return Result<decimal>.Failure(PlayerErrors.SystemUnavailable);
            }

            foreach (var row in page.Value?.Items ?? [])
            {
                // A row without a date or amount cannot be placed in a day, so the total would be a guess.
                if (row.CreateDateTime is not { } posted || row.Amount is not { } amount)
                {
                    LogUnreadableTransaction(logger);
                    return Result<decimal>.Failure(PlayerErrors.SystemUnavailable);
                }

                if (posted < dayStart)
                {
                    return Result<decimal>.Success(Total());
                }

                if (amount < 0m)
                {
                    spent -= amount;
                    if (PostingIds.IsDebit(row.ExternalTransactionId))
                    {
                        debits.Add(row.ExternalTransactionId!);
                    }
                }
                else if (amount > 0m && PostingIds.IsCredit(row.ExternalTransactionId))
                {
                    credits.Add(("D" + row.ExternalTransactionId![1..], amount));
                }
            }

            if (NextSkip(page.Value?.NextPageLink) is not { } next || next == skip)
            {
                return Result<decimal>.Success(Total());
            }

            skip = next;
        }

        // Too many transactions today to read within the time budget (O-08).
        LogTooManyTransactions(logger, MaxTransactionPages);
        return Result<decimal>.Failure(PlayerErrors.SystemUnavailable);

        // A credit returns its debit only when that debit is one of today's; an earlier day's refund does not raise today's limit.
        decimal Total() =>
            Math.Max(0m, spent - credits.Where(c => debits.Contains(c.DebitKey)).Sum(c => c.Amount));
    }

    /// <summary>The <c>$skip</c> value of a <c>NextPageLink</c>; null when there is no next page.</summary>
    internal static string? NextSkip(string? nextPageLink)
    {
        if (string.IsNullOrWhiteSpace(nextPageLink))
        {
            return null;
        }

        var query = nextPageLink.IndexOf('?', StringComparison.Ordinal) is var mark and >= 0 ? nextPageLink[(mark + 1)..] : string.Empty;
        foreach (var part in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var pair = part.Split('=', 2);
            if (pair.Length == 2 && Uri.UnescapeDataString(pair[0]) == "$skip")
            {
                var value = Uri.UnescapeDataString(pair[1]);
                return value.Length == 0 ? null : value;
            }
        }

        return null;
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
            RankName = string.IsNullOrWhiteSpace(profile.RankName) ? null : profile.RankName.Trim(),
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

    [LoggerMessage(EventId = 1221, Level = LogLevel.Warning,
        Message = "nConnect account transaction without CreateDateTime or Amount; today's spending is not known.")]
    private static partial void LogUnreadableTransaction(ILogger logger);

    [LoggerMessage(EventId = 1222, Level = LogLevel.Warning,
        Message = "More than {Pages} pages of today's account transactions; today's spending is not known.")]
    private static partial void LogTooManyTransactions(ILogger logger, int pages);
}
