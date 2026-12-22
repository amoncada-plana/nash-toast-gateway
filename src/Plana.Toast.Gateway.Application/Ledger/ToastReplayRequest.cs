using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>A Toast request to check against earlier ones (D-05).</summary>
public sealed record ToastReplayRequest
{
    /// <summary>Toast-Transaction-GUID header.</summary>
    public required string TransactionGuid { get; init; }

    /// <summary>Toast-Transaction-Type header.</summary>
    public required LoyaltyTransactionType TransactionType { get; init; }

    /// <summary>Property of the restaurant.</summary>
    public required string PropertyId { get; init; }

    /// <summary>Toast-Restaurant-External-ID header.</summary>
    public required string RestaurantExternalId { get; init; }

    /// <summary>The loyalty identifier, or null when the request has none. Never stored or logged.</summary>
    public string? Identifier { get; init; }

    /// <summary>Toast order.</summary>
    public string? OrderGuid { get; init; }

    /// <summary>Toast check.</summary>
    public string? CheckGuid { get; init; }

    /// <summary>Check display number.</summary>
    public string? CheckNumber { get; init; }

    /// <summary>REVERSE only: the transaction to reverse.</summary>
    public string? ReversedTransactionGuid { get; init; }

    /// <inheritdoc />
    public override string ToString() => $"{nameof(ToastReplayRequest)}({TransactionType}, {TransactionGuid})";
}
