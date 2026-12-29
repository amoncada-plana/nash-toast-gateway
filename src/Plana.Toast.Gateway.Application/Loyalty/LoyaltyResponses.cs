using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Loyalty;

/// <summary>Responses shared by the loyalty handlers.</summary>
internal static class LoyaltyResponses
{
    /// <summary>Rejection text: not one of our offers, or nothing can be paid with it now.</summary>
    public const string OfferNotAvailable = "Offer not available.";

    public static Result<LoyaltyTransactionResponse> Accept(ResponseCheck? check = null) =>
        Result<LoyaltyTransactionResponse>.Success(new LoyaltyTransactionResponse
        {
            TransactionStatus = LoyaltyTransactionStatus.Accept,
            CheckResponse = check,
        });

    /// <summary>
    /// Rejects every submitted redemption (T-46), so no discount stays on the check without a debit (D-39). Null when there
    /// is nothing to reject.
    /// </summary>
    public static IReadOnlyList<RejectedRedemption>? RejectAll(IReadOnlyList<Redemption>? redemptions, string message = OfferNotAvailable) =>
        redemptions is { Count: > 0 }
            ? [.. redemptions.Select(r => new RejectedRedemption { Redemption = r, Message = message })]
            : null;
}
