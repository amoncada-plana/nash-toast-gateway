using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Loyalty;

/// <summary>
/// LOYALTY_REDEEM: ACCEPT without posting to OASIS (UC-01). The debit (D-38) is added here with UC-02 and
/// UC-03. Until then redemptions are rejected, because the gateway offers none (D-39).
/// </summary>
public sealed class LoyaltyRedeemHandler : ILoyaltyTransactionHandler
{
    /// <inheritdoc />
    public LoyaltyTransactionType TransactionType => LoyaltyTransactionType.LoyaltyRedeem;

    /// <inheritdoc />
    public Task<Result<LoyaltyTransactionResponse>> HandleAsync(LoyaltyRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var rejected = LoyaltyResponses.RejectAll(request.Transaction.CheckTransactionInformation?.Redemptions);
        return Task.FromResult(LoyaltyResponses.Accept(
            rejected is null ? null : new ResponseCheck { RejectedRedemptions = rejected }));
    }
}
