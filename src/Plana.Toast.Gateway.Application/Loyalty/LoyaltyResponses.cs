using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Loyalty;

/// <summary>Responses shared by the loyalty handlers.</summary>
internal static class LoyaltyResponses
{
    private const string OfferNotAvailable = "Offer not available.";

    public static Result<LoyaltyTransactionResponse> Accept(ResponseCheck? check = null) =>
        Result<LoyaltyTransactionResponse>.Success(new LoyaltyTransactionResponse
        {
            TransactionStatus = LoyaltyTransactionStatus.Accept,
            CheckResponse = check,
        });

    /// <summary>
    /// Rejects every submitted redemption (T-46). The gateway offers nothing today (D-39), so accepting one would give
    /// a discount that is never debited. Null when there is nothing to reject.
    /// </summary>
    public static IReadOnlyList<RejectedRedemption>? RejectAll(IReadOnlyList<Redemption>? redemptions) =>
        redemptions is { Count: > 0 }
            ? [.. redemptions.Select(r => new RejectedRedemption { Redemption = r, Message = OfferNotAvailable })]
            : null;
}
