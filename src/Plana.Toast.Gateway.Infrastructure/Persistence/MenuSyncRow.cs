namespace Plana.Toast.Gateway.Infrastructure.Persistence;

/// <summary>Table <c>menu_sync</c>: one row per restaurant (ledger-schema-proposal.md §3.1).</summary>
internal sealed class MenuSyncRow
{
    public required string RestaurantExternalId { get; set; }

    public required string PropertyId { get; set; }

    public string? ToastLastUpdated { get; set; }

    /// <summary>Null = the menu was never read, so no offers (D-13).</summary>
    public DateTimeOffset? LastSuccessAt { get; set; }

    public DateTimeOffset? LastAttemptAt { get; set; }

    public string? LastError { get; set; }

    /// <inheritdoc />
    public override string ToString() => $"{nameof(MenuSyncRow)}({RestaurantExternalId})";
}
