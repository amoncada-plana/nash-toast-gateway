using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Loyalty;

/// <summary>LOYALTY_SIGNUP: always declined, enrollment happens at the Players Club (D-20).</summary>
public sealed class LoyaltySignupHandler : ILoyaltyTransactionHandler
{
    /// <inheritdoc />
    public LoyaltyTransactionType TransactionType => LoyaltyTransactionType.LoyaltySignup;

    /// <inheritdoc />
    public Task<Result<LoyaltyTransactionResponse>> HandleAsync(LoyaltyRequest request, CancellationToken cancellationToken) =>
        Task.FromResult(Result<LoyaltyTransactionResponse>.Failure(LoyaltyErrors.SignupNotSupported));
}
