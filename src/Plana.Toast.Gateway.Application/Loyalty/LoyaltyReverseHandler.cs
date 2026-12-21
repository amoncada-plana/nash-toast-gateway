using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Loyalty;

/// <summary>
/// LOYALTY_REVERSE: ACCEPT without posting to OASIS (UC-01), since nothing was debited. The credit (D-38) is added
/// here with UC-04: voided check first; refunds depend on O-49.
/// </summary>
public sealed class LoyaltyReverseHandler : ILoyaltyTransactionHandler
{
    /// <inheritdoc />
    public LoyaltyTransactionType TransactionType => LoyaltyTransactionType.LoyaltyReverse;

    /// <inheritdoc />
    public Task<Result<LoyaltyTransactionResponse>> HandleAsync(LoyaltyRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(LoyaltyResponses.Accept());
}
