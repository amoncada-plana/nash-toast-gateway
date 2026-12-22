namespace Plana.Toast.Gateway.Infrastructure.Persistence;

/// <summary>Table <c>toast_transaction</c>: one row per Toast request that posts or could post value.</summary>
internal sealed class ToastTransactionRow
{
    public long Id { get; set; }

    public required string ToastTransactionGuid { get; set; }

    public required string TransactionType { get; set; }

    public required string PropertyId { get; set; }

    public required string RestaurantExternalId { get; set; }

    public byte[]? IdentifierHash { get; set; }

    public string? IdentifierHashKeyId { get; set; }

    public string? ProviderKey { get; set; }

    /// <summary>Stored as it is (D-43); never logged.</summary>
    public string? ProviderPlayerId { get; set; }

    public string? OrderGuid { get; set; }

    public string? CheckGuid { get; set; }

    public string? CheckNumber { get; set; }

    public string? ReversedTransactionGuid { get; set; }

    public required string Status { get; set; }

    public short? ResponseHttpStatus { get; set; }

    public string? ResponseBody { get; set; }

    public DateTimeOffset ReceivedAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    /// <inheritdoc />
    public override string ToString() => $"{nameof(ToastTransactionRow)}({Id})";
}
