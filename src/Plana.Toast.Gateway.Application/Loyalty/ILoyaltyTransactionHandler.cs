using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Loyalty;

/// <summary>Handles one Toast loyalty transaction type.</summary>
public interface ILoyaltyTransactionHandler
{
    /// <summary>The type this handler answers.</summary>
    LoyaltyTransactionType TransactionType { get; }

    /// <summary>Returns an ACCEPT response, or an error that <see cref="LoyaltyErrorCatalogue"/> maps to a Toast code.</summary>
    Task<Result<LoyaltyTransactionResponse>> HandleAsync(LoyaltyRequest request, CancellationToken cancellationToken);
}
