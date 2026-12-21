using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Loyalty;

/// <summary>Routes a transaction to its handler. A type without one (LOYALTY_TRANSFER) is not supported (D-22).</summary>
public sealed class LoyaltyDispatcher(IEnumerable<ILoyaltyTransactionHandler> handlers)
{
    private readonly Dictionary<LoyaltyTransactionType, ILoyaltyTransactionHandler> _handlers =
        handlers.ToDictionary(h => h.TransactionType);

    /// <summary>True when the type has a handler.</summary>
    public bool Supports(LoyaltyTransactionType type) => _handlers.ContainsKey(type);

    /// <summary>Runs the handler of <paramref name="type"/>.</summary>
    public Task<Result<LoyaltyTransactionResponse>> DispatchAsync(
        LoyaltyTransactionType type, LoyaltyRequest request, CancellationToken cancellationToken) =>
        _handlers.TryGetValue(type, out var handler)
            ? handler.HandleAsync(request, cancellationToken)
            : Task.FromResult(Result<LoyaltyTransactionResponse>.Failure(LoyaltyErrors.UnsupportedType));
}
