using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Tests.Shared;

/// <summary>In-memory player system (P1.1.3). Linked into the test projects that need it.</summary>
internal sealed class InMemoryPlayerLookup : IPlayerLookup
{
    public const string SystemKey = "FAKE";

    private readonly Dictionary<string, PlayerSnapshot> _byCard = new(StringComparer.Ordinal);
    private readonly Dictionary<string, PlayerSnapshot> _byNumber = new(StringComparer.Ordinal);

    /// <summary>Every call answers "system unavailable".</summary>
    public bool IsDown { get; set; }

    /// <summary>Every call waits until it is cancelled.</summary>
    public bool Hangs { get; set; }

    /// <summary>Every call throws this.</summary>
    public Exception? Throws { get; set; }

    public int Calls { get; private set; }

    public static PlayerSnapshot Player(string key = "900000601") => new()
    {
        Player = new PlayerRef(SystemKey, key),
        FirstName = "Pat",
        LastName = "Samplesurname",
        IsActive = true,
        IsBarred = false,
        IsPrivate = false,
        IsPinProtected = false,
        Points = new PlayerAccountBalance(12_500m, IsFrozen: false, IsPinProtected: false) { AccountKey = "16" },
        Comps = new PlayerAccountBalance(45m, IsFrozen: false, IsPinProtected: false) { AccountKey = "17" },
        PointsPerDollar = 100,
    };

    public static PlayerCardStatus GoodCard { get; } = new(IsActive: true, IsLost: false, IsExpired: false, IsPinProtected: false);

    public void Add(string card, PlayerSnapshot player, string? printedNumber = null)
    {
        _byCard[card] = player;
        if (printedNumber is not null)
        {
            _byNumber[printedNumber] = player;
        }
    }

    public Task<Result<PlayerSnapshot>> FindByCardAsync(string cardValue, PropertySettings property, CancellationToken cancellationToken) =>
        AnswerAsync(() => _byCard.TryGetValue(cardValue, out var p) ? p with { Card = p.Card ?? GoodCard } : null, cancellationToken);

    public Task<Result<PlayerSnapshot>> FindByPrintedNumberAsync(string printedNumber, PropertySettings property, CancellationToken cancellationToken) =>
        AnswerAsync(() => _byNumber.TryGetValue(printedNumber, out var p) ? p with { Card = null } : null, cancellationToken);

    public Task<Result<PlayerSnapshot>> GetAsync(PlayerRef player, PropertySettings property, CancellationToken cancellationToken) =>
        AnswerAsync(() => _byCard.Values.FirstOrDefault(p => p.Player == player) is { } p ? p with { Card = null } : null, cancellationToken);

    public async Task<Result<IReadOnlyList<PlayerSummary>>> SearchAsync(
        PlayerSearchCriteria criteria, PropertySettings property, CancellationToken cancellationToken)
    {
        var found = await AnswerAsync(() => _byCard.Values.FirstOrDefault(p => p.LastName == criteria.LastName), cancellationToken);
        return found.IsSuccess
            ? Result<IReadOnlyList<PlayerSummary>>.Success([new(found.Value.Player, found.Value.FirstName, found.Value.LastName)])
            : Result<IReadOnlyList<PlayerSummary>>.Failure(found.Error);
    }

    /// <summary>Today's spending per account key; an account not listed spent nothing.</summary>
    public Dictionary<string, decimal> SpentToday { get; } = new(StringComparer.Ordinal);

    /// <summary>Reading today's spending answers "system unavailable".</summary>
    public bool SpendingIsDown { get; set; }

    public int SpendingReads { get; private set; }

    public Task<Result<decimal>> GetSpentTodayAsync(
        PlayerRef player, string accountKey, PropertySettings property, CancellationToken cancellationToken)
    {
        SpendingReads++;
        return Task.FromResult(SpendingIsDown || IsDown
            ? Result<decimal>.Failure(PlayerErrors.SystemUnavailable)
            : Result<decimal>.Success(SpentToday.GetValueOrDefault(accountKey)));
    }

    private async Task<Result<PlayerSnapshot>> AnswerAsync(Func<PlayerSnapshot?> find, CancellationToken cancellationToken)
    {
        Calls++;
        if (Throws is not null)
        {
            throw Throws;
        }

        if (Hangs)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }

        if (IsDown)
        {
            return Result<PlayerSnapshot>.Failure(PlayerErrors.SystemUnavailable);
        }

        return find() is { } player ? Result<PlayerSnapshot>.Success(player) : Result<PlayerSnapshot>.Failure(PlayerErrors.NotFound);
    }
}
