using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Plana.Toast.Gateway.Infrastructure.Persistence;

/// <summary>Table <c>ledger_entry</c> (ledger-schema-proposal.md §2.2).</summary>
internal sealed class LedgerEntryConfiguration : IEntityTypeConfiguration<LedgerEntryRow>
{
    public void Configure(EntityTypeBuilder<LedgerEntryRow> builder)
    {
        builder.ToTable(LedgerNames.LedgerEntryTable, t =>
        {
            t.HasCheckConstraint("ck_ledger_entry_amount_positive", "amount > 0");
            t.HasCheckConstraint("ck_ledger_entry_entry_type", "entry_type IN ('DEBIT', 'CREDIT')");
            t.HasCheckConstraint("ck_ledger_entry_value_kind", "value_kind IN ('POINTS', 'COMPS')");
            t.HasCheckConstraint("ck_ledger_entry_origin", "origin IN ('TOAST', 'SAFETY_NET', 'RECONCILIATION', 'MANUAL')");
            t.HasCheckConstraint("ck_ledger_entry_status", "status IN ('PENDING', 'POSTED', 'REVERSED', 'FAILED', 'REJECTED')");
            t.HasCheckConstraint("ck_ledger_entry_credit_has_debit", "(entry_type = 'CREDIT') = (original_entry_id IS NOT NULL)");
            t.HasCheckConstraint("ck_ledger_entry_points_have_rate",
                "(value_kind = 'POINTS') = (points IS NOT NULL AND points_per_dollar IS NOT NULL)");
            t.HasCheckConstraint("ck_ledger_entry_key_unless_rejected", "status = 'REJECTED' OR idempotency_key IS NOT NULL");
        });

        builder.HasKey(r => r.Id).HasName("pk_ledger_entry");
        builder.Property(r => r.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(r => r.ToastTransactionId).HasColumnName("toast_transaction_id");
        builder.Property(r => r.PropertyId).HasColumnName("property_id").HasMaxLength(32);
        builder.Property(r => r.EntryType).HasColumnName("entry_type").HasMaxLength(6);
        builder.Property(r => r.ValueKind).HasColumnName("value_kind").HasMaxLength(6);
        builder.Property(r => r.Origin).HasColumnName("origin").HasMaxLength(16);
        builder.Property(r => r.Status).HasColumnName("status").HasMaxLength(10);
        builder.Property(r => r.StatusReason).HasColumnName("status_reason").HasMaxLength(50);
        builder.Property(r => r.ProviderKey).HasColumnName("provider_key").HasMaxLength(12);
        builder.Property(r => r.ProviderPlayerId).HasColumnName("provider_player_id").HasMaxLength(50);
        builder.Property(r => r.ProviderAccountId).HasColumnName("provider_account_id").HasMaxLength(50);
        builder.Property(r => r.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(20);
        builder.Property(r => r.ProviderTransactionId).HasColumnName("provider_transaction_id").HasMaxLength(50);
        builder.Property(r => r.OriginalEntryId).HasColumnName("original_entry_id");
        builder.Property(r => r.OfferIdentifier).HasColumnName("offer_identifier").HasMaxLength(100);
        builder.Property(r => r.AppliedDiscountGuid).HasColumnName("applied_discount_guid").HasMaxLength(100);
        builder.Property(r => r.Amount).HasColumnName("amount").HasPrecision(12, 2);
        builder.Property(r => r.Points).HasColumnName("points");
        builder.Property(r => r.PointsPerDollar).HasColumnName("points_per_dollar");
        builder.Property(r => r.EligibleTotal).HasColumnName("eligible_total").HasPrecision(12, 2);
        builder.Property(r => r.NeedsReview).HasColumnName("needs_review");
        builder.Property(r => r.EmployeeRef).HasColumnName("employee_ref").HasMaxLength(100);
        builder.Property(r => r.ToastBusinessDate).HasColumnName("toast_business_date");
        builder.Property(r => r.GamingDate).HasColumnName("gaming_date");
        builder.Property(r => r.CreatedAt).HasColumnName("created_at");
        builder.Property(r => r.PostedAt).HasColumnName("posted_at");
        builder.Property(r => r.UpdatedAt).HasColumnName("updated_at");

        builder.HasOne<ToastTransactionRow>().WithMany().HasForeignKey(r => r.ToastTransactionId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_ledger_entry_toast_transaction");
        builder.HasOne<LedgerEntryRow>().WithMany().HasForeignKey(r => r.OriginalEntryId)
            .OnDelete(DeleteBehavior.Restrict).HasConstraintName("fk_ledger_entry_original_entry");

        // An OASIS ID is used once among entries that are not FAILED: a credit confirmed as not posted is retried with the
        // same ID, so OASIS still refuses it if it was posted after all.
        builder.HasIndex(r => r.IdempotencyKey).IsUnique().HasDatabaseName(LedgerNames.IdempotencyKeyIndex)
            .HasFilter("status <> 'FAILED'");

        // D-15: a debit has at most one credit that is not FAILED, so the database itself refuses a second one.
        builder.HasIndex(r => r.OriginalEntryId).IsUnique().HasDatabaseName(LedgerNames.OneCreditPerDebitIndex)
            .HasFilter("entry_type = 'CREDIT' AND status <> 'FAILED'");
        builder.HasIndex(r => r.CreatedAt).HasDatabaseName("ix_ledger_entry_pending").HasFilter("status = 'PENDING'");
        builder.HasIndex(r => r.UpdatedAt).HasDatabaseName("ix_ledger_entry_needs_review").HasFilter("needs_review");
        builder.HasIndex(r => new { r.PropertyId, r.GamingDate }).HasDatabaseName("ix_ledger_entry_property_gaming_date");
        builder.HasIndex(r => r.ToastTransactionId).HasDatabaseName("ix_ledger_entry_toast_transaction_id");
    }
}
