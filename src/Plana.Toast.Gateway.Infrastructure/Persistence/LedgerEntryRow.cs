namespace Plana.Toast.Gateway.Infrastructure.Persistence;

/// <summary>Table <c>ledger_entry</c>: one row per debit or credit.</summary>
internal sealed class LedgerEntryRow
{
    public long Id { get; set; }

    public long? ToastTransactionId { get; set; }

    public required string PropertyId { get; set; }

    public required string EntryType { get; set; }

    public required string ValueKind { get; set; }

    public required string Origin { get; set; }

    public required string Status { get; set; }

    public string? StatusReason { get; set; }

    public required string ProviderKey { get; set; }

    /// <summary>Stored as it is (D-43); never logged.</summary>
    public required string ProviderPlayerId { get; set; }

    public string? ProviderAccountId { get; set; }

    public string? IdempotencyKey { get; set; }

    public string? ProviderTransactionId { get; set; }

    public long? OriginalEntryId { get; set; }

    public string? OfferIdentifier { get; set; }

    public string? AppliedDiscountGuid { get; set; }

    public decimal Amount { get; set; }

    public long? Points { get; set; }

    public int? PointsPerDollar { get; set; }

    public decimal? EligibleTotal { get; set; }

    public bool NeedsReview { get; set; }

    public string? EmployeeRef { get; set; }

    public DateOnly? ToastBusinessDate { get; set; }

    public DateOnly? GamingDate { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? PostedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    /// <inheritdoc />
    public override string ToString() => $"{nameof(LedgerEntryRow)}({Id})";
}
