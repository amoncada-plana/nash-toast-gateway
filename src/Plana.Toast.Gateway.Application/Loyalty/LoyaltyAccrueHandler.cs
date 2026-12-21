using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Loyalty;

/// <summary>LOYALTY_ACCRUE: always ACCEPT, never posted. No points are earned through Toast (scope §7).</summary>
public sealed class LoyaltyAccrueHandler : ILoyaltyTransactionHandler
{
    /// <inheritdoc />
    public LoyaltyTransactionType TransactionType => LoyaltyTransactionType.LoyaltyAccrue;

    /// <inheritdoc />
    public Task<Result<LoyaltyTransactionResponse>> HandleAsync(LoyaltyRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(LoyaltyResponses.Accept());
}
