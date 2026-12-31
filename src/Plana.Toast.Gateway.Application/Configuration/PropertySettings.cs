namespace Plana.Toast.Gateway.Application.Configuration;

/// <summary>
/// Rules and values that differ per casino (property). Read through <see cref="IPropertySettingsProvider"/>, never
/// hard-coded. Kept in configuration files until they move to PostgreSQL before UAT (D-40).
/// </summary>
public sealed record PropertySettings
{
    /// <summary>Short property id, e.g. <c>nash</c>.</summary>
    public required string Id { get; init; }

    /// <summary>Player-system key (D-18), e.g. <c>NCONNECT</c>.</summary>
    public required string PlayerSystem { get; init; }

    /// <summary>Staff may type the number printed on the card.</summary>
    public required bool KeyedAccountNumberAllowed { get; init; }

    /// <summary>Account type code of the points account in the player system (O-36).</summary>
    public required string PointsAccountType { get; init; }

    /// <summary>Account type code of the comps account in the player system (O-36).</summary>
    public required string CompsAccountType { get; init; }

    /// <summary>
    /// Transaction type code of a debit in the player system (nConnect: Withdraw <c>"5"</c>, the only debit type that can be
    /// posted idempotently; O-13, V-12, V-13).
    /// </summary>
    public required string DebitTransactionType { get; init; }

    /// <summary>
    /// Name of the Toast menu tag that marks items or menu groups points may pay (D-13), e.g. <c>Points eligible</c>.
    /// Compared without regard to case. When no item of the menu has it, the whole check counts.
    /// </summary>
    public required string PointsEligibleTag { get; init; }

    /// <summary>Name of the Toast menu tag for comps (D-13), e.g. <c>Comp eligible</c>. Compared without regard to case.</summary>
    public required string CompsEligibleTag { get; init; }

    /// <summary>Account type code of the promo account; needed only when the template uses <c>{Promo}</c>.</summary>
    public string? PromoAccountType { get; init; }

    /// <summary>Balance summary text (D-11), see <see cref="Players.BalanceTemplate"/>.</summary>
    public required string BalanceDisplayTemplate { get; init; }

    /// <summary>The gateway's own points limits, in points (D-48, D-49). None by default, as in OASIS.</summary>
    public AccountLimits PointsLimits { get; init; } = AccountLimits.None;

    /// <summary>The gateway's own comps limits, in dollars (D-48, D-49), e.g. $500 per gaming day at The Nash.</summary>
    public AccountLimits CompsLimits { get; init; } = AccountLimits.None;
}
