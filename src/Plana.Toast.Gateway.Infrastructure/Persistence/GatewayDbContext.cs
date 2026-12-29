using Microsoft.EntityFrameworkCore;

namespace Plana.Toast.Gateway.Infrastructure.Persistence;

/// <summary>The gateway database (PostgreSQL). Tables and constraints: <c>docs/ledger-schema-proposal.md</c>.</summary>
public sealed class GatewayDbContext(DbContextOptions<GatewayDbContext> options) : DbContext(options)
{
    internal DbSet<ToastTransactionRow> ToastTransactions => Set<ToastTransactionRow>();

    internal DbSet<LedgerEntryRow> LedgerEntries => Set<LedgerEntryRow>();

    internal DbSet<LedgerEntryHistoryRow> LedgerEntryHistory => Set<LedgerEntryHistoryRow>();

    internal DbSet<MenuSyncRow> MenuSyncs => Set<MenuSyncRow>();

    internal DbSet<MenuItemRow> MenuItems => Set<MenuItemRow>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GatewayDbContext).Assembly);
    }
}
