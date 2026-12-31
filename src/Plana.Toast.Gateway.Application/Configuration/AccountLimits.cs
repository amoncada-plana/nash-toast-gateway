namespace Plana.Toast.Gateway.Application.Configuration;

/// <summary>
/// The gateway's own limits of one account at a property (D-48, D-49): a property-wide value and values per club rank, like
/// the OASIS rank limits. A rank value replaces the property-wide value of the same kind (per transaction or daily); a kind
/// the rank does not set falls back to the property-wide one.
/// </summary>
public sealed record AccountLimits
{
    /// <summary>No limits at all.</summary>
    public static AccountLimits None { get; } = new();

    /// <summary>Property-wide values, for ranks that have none of their own.</summary>
    public AccountLimit Default { get; init; } = AccountLimit.None;

    /// <summary>Values per club rank name (OASIS <c>PlayerProfile.RankName</c>), compared without regard to case.</summary>
    public IReadOnlyDictionary<string, AccountLimit> ByRank { get; init; } =
        new Dictionary<string, AccountLimit>(StringComparer.OrdinalIgnoreCase);

    /// <summary>The limits of a player with this rank; the property-wide ones when the rank is unknown or has none.</summary>
    public AccountLimit For(string? rankName)
    {
        if (rankName is null || !ByRank.TryGetValue(rankName.Trim(), out var rank))
        {
            return Default;
        }

        return new AccountLimit(rank.PerTransaction ?? Default.PerTransaction, rank.Daily ?? Default.Daily);
    }
}
