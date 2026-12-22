using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>A recorded Toast request.</summary>
public sealed record ToastTransactionRecord
{
    /// <summary>Ledger id.</summary>
    public required long Id { get; init; }

    /// <summary>Toast-Transaction-GUID header.</summary>
    public required string TransactionGuid { get; init; }

    /// <summary>Toast-Transaction-Type header.</summary>
    public required LoyaltyTransactionType TransactionType { get; init; }

    /// <summary>Hash of the loyalty identifier, when there was one.</summary>
    public IdentifierHash? IdentifierHash { get; init; }

    /// <summary>Player the identifier belonged to, when there was one.</summary>
    public PlayerRef? Player { get; init; }

    /// <summary>Processing or completed.</summary>
    public required ToastTransactionStatus Status { get; init; }

    /// <summary>Saved HTTP status; set when completed.</summary>
    public int? ResponseHttpStatus { get; init; }

    /// <summary>Saved response body; set when completed with a body.</summary>
    public string? ResponseBody { get; init; }

    /// <inheritdoc />
    public override string ToString() => $"{nameof(ToastTransactionRecord)}({Id}, {TransactionType}, {Status})";
}
