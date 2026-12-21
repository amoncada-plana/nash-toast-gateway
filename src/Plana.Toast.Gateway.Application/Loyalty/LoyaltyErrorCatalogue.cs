using System.Collections.Frozen;

using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Loyalty;

/// <summary>Maps gateway errors to the codes the Loyalty API documents (D-22).</summary>
public static class LoyaltyErrorCatalogue
{
    private static readonly LoyaltyErrorReply AccountInvalid = new(400, LoyaltyTransactionStatus.ErrorAccountInvalid);

    // No loyalty code means "system unavailable", so the answer is HTTP 500 until Toast says otherwise (O-51).
    private static readonly LoyaltyErrorReply Unavailable = new(500, null);

    private static readonly FrozenDictionary<string, LoyaltyErrorReply> Replies = new Dictionary<string, LoyaltyErrorReply>
    {
        [LoyaltyErrors.InvalidApiKey.Code] = new(400, LoyaltyTransactionStatus.ErrorInvalidToken),
        [LoyaltyErrors.UnknownRestaurant.Code] = new(400, LoyaltyTransactionStatus.ErrorInvalidRestaurant),
        [LoyaltyErrors.UnsupportedType.Code] = new(400, LoyaltyTransactionStatus.ErrorInvalidToastTransactionType),
        [LoyaltyErrors.InvalidRequest.Code] = new(400, LoyaltyTransactionStatus.ErrorInvalidInputProperties),
        [LoyaltyErrors.TransactionNotFound.Code] = new(400, LoyaltyTransactionStatus.ErrorTransactionDoesNotExist),
        [LoyaltyErrors.SignupNotSupported.Code] = AccountInvalid,

        // 404 for an unknown account: spec schemas ResponseSearch and ResponseCheck (T-24, T-53).
        [PlayerErrors.NotFound.Code] = new(404, LoyaltyTransactionStatus.ErrorAccountInvalid),
        [PlayerErrors.TooManyMatches.Code] = new(400, LoyaltyTransactionStatus.ErrorInvalidInputProperties),
        [PlayerErrors.Ambiguous.Code] = AccountInvalid,
        [PlayerErrors.Barred.Code] = AccountInvalid,
        [PlayerErrors.Inactive.Code] = AccountInvalid,
        [PlayerErrors.PinProtected.Code] = AccountInvalid,
        [PlayerErrors.CardLost.Code] = AccountInvalid,
        [PlayerErrors.CardInactive.Code] = AccountInvalid,
        [PlayerErrors.CardExpired.Code] = AccountInvalid,
        [PlayerErrors.AccountFrozen.Code] = AccountInvalid,
        [PlayerErrors.InvalidIdentifier.Code] = AccountInvalid,
        [PlayerErrors.SystemUnavailable.Code] = Unavailable,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>The reply for an error; an unmapped error is an unexpected failure (HTTP 500).</summary>
    public static LoyaltyErrorReply Map(Error error) => Replies.GetValueOrDefault(error.Code, Unavailable);
}
