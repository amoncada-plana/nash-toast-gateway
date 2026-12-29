using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Loyalty;

/// <summary>Offers returned with LOYALTY_INQUIRE, and the verdict on the redemptions Toast submitted with it.</summary>
/// <param name="Offers">Offers for the player and the check.</param>
/// <param name="MaxRedemptions">Redemption limit (0 = none, T-23).</param>
/// <param name="Applied">Submitted redemptions that are still valid (T-45); null when there are none.</param>
/// <param name="Rejected">Submitted redemptions that are not valid; null when there are none.</param>
public sealed record LoyaltyOffers(
    IReadOnlyList<Offer> Offers,
    int MaxRedemptions,
    IReadOnlyList<Redemption>? Applied = null,
    IReadOnlyList<RejectedRedemption>? Rejected = null)
{
    /// <summary>The <see cref="Applied"/> redemptions with their kind and amount, in the same order: what LOYALTY_REDEEM posts.</summary>
    public IReadOnlyList<AcceptedRedemption> Accepted { get; init; } = [];
}
