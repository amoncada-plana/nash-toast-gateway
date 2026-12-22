using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>A Toast request to record before it is processed.</summary>
public sealed record NewToastTransaction
{
    /// <summary>Toast-Transaction-GUID header.</summary>
    public required string TransactionGuid { get; init; }

    /// <summary>Toast-Transaction-Type header.</summary>
    public required LoyaltyTransactionType TransactionType { get; init; }

    /// <summary>Property of the restaurant.</summary>
    public required string PropertyId { get; init; }

    /// <summary>Toast-Restaurant-External-ID header.</summary>
    public required string RestaurantExternalId { get; init; }

    /// <summary>Hash of the loyalty identifier; null when the request has none (ACCRUE may not).</summary>
    public IdentifierHash? IdentifierHash { get; init; }

    /// <summary>Player the identifier belongs to; null when there is none.</summary>
    public PlayerRef? Player { get; init; }

    /// <summary>Toast order.</summary>
    public string? OrderGuid { get; init; }

    /// <summary>Toast check.</summary>
    public string? CheckGuid { get; init; }

    /// <summary>Check display number.</summary>
    public string? CheckNumber { get; init; }

    /// <summary>REVERSE only: the <c>transactionId</c> Toast asks to reverse.</summary>
    public string? ReversedTransactionGuid { get; init; }

    /// <inheritdoc />
    public override string ToString() => $"{nameof(NewToastTransaction)}({TransactionType}, {TransactionGuid})";
}
