using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Plana.Toast.Gateway.Infrastructure.Persistence;

/// <summary>Table <c>ledger_entry_history</c> (ledger-schema-proposal.md §2.3).</summary>
internal sealed class LedgerEntryHistoryConfiguration : IEntityTypeConfiguration<LedgerEntryHistoryRow>
{
    public void Configure(EntityTypeBuilder<LedgerEntryHistoryRow> builder)
    {
        builder.ToTable(LedgerNames.HistoryTable);

        builder.HasKey(r => r.Id).HasName("pk_ledger_entry_history");
        builder.Property(r => r.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(r => r.LedgerEntryId).HasColumnName("ledger_entry_id");
        builder.Property(r => r.OldStatus).HasColumnName("old_status").HasMaxLength(10);
        builder.Property(r => r.NewStatus).HasColumnName("new_status").HasMaxLength(10);
        builder.Property(r => r.Reason).HasColumnName("reason").HasMaxLength(50);
        builder.Property(r => r.ChangedBy).HasColumnName("changed_by").HasMaxLength(50);
        builder.Property(r => r.ChangedAt).HasColumnName("changed_at");

        builder.HasOne<LedgerEntryRow>().WithMany().HasForeignKey(r => r.LedgerEntryId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_ledger_entry_history_ledger_entry");
        builder.HasIndex(r => r.LedgerEntryId).HasDatabaseName("ix_ledger_entry_history_ledger_entry_id");
    }
}
