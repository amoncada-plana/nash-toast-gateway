using Plana.Toast.Gateway.Application.Players;

namespace Plana.Toast.Gateway.Application.Loyalty;

/// <summary>
/// Returns no offers and <c>maxRedemptions = 0</c> (D-32), and rejects every submitted redemption, until the D-38 offers
/// are built (D-39).
/// </summary>
public sealed class NoLoyaltyOffers : ILoyaltyOfferProvider
{
    /// <inheritdoc />
    public Task<LoyaltyOffers> GetOffersAsync(IdentifiedPlayer player, LoyaltyRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return Task.FromResult(new LoyaltyOffers(
            [],
            MaxRedemptions: 0,
            Rejected: LoyaltyResponses.RejectAll(request.Transaction.CheckTransactionInformation?.Redemptions)));
    }
}
