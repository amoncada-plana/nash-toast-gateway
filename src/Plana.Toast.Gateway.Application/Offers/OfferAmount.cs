using Plana.Toast.Gateway.Application.Common;

namespace Plana.Toast.Gateway.Application.Offers;

/// <summary>
/// Amount of a points or comps offer (D-38): the lowest of the eligible total less the other offer already applied, what
/// the player can spend, and the limits (D-48, D-49). Zero means no offer.
/// </summary>
public static class OfferAmount
{
    /// <summary>The offer amount; never negative.</summary>
    /// <param name="eligible">Eligible total of the check for this kind (<see cref="EligibleTotal"/>).</param>
    /// <param name="available">What the player can spend, in dollars, rounded down (D-33, D-36).</param>
    /// <param name="otherOffer">Amount of the other kind's offer already applied to the check, so together they never exceed the eligible total.</param>
    /// <param name="remainingDailyLimit">Daily limit left today; null when no limit applies.</param>
    /// <param name="perTransactionLimit">Limit of one redemption; null when no limit applies.</param>
    public static Money Calculate(
        Money eligible, Money available, Money otherOffer = default, Money? remainingDailyLimit = null, Money? perTransactionLimit = null)
    {
        var amount = Min(eligible - otherOffer, available);
        if (remainingDailyLimit is { } daily)
        {
            amount = Min(amount, daily);
        }

        if (perTransactionLimit is { } single)
        {
            amount = Min(amount, single);
        }

        return amount > Money.Zero ? amount : Money.Zero;
    }

    private static Money Min(Money left, Money right) => left <= right ? left : right;
}
