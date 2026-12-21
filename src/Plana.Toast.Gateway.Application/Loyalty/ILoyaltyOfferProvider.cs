using Plana.Toast.Gateway.Application.Players;

namespace Plana.Toast.Gateway.Application.Loyalty;

/// <summary>
/// Builds the offers of a LOYALTY_INQUIRE response, separately from player lookup (D-39). The points and comps
/// offers (D-38) are added here with UC-02 and UC-03.
/// </summary>
public interface ILoyaltyOfferProvider
{
    /// <summary>
    /// Offers for an accepted player and the check in the request. Also decides on the redemptions already in the
    /// request: Toast sends LOYALTY_INQUIRE again during payment, with the applied offers in it (T-45).
    /// </summary>
    Task<LoyaltyOffers> GetOffersAsync(IdentifiedPlayer player, LoyaltyRequest request, CancellationToken cancellationToken);
}
