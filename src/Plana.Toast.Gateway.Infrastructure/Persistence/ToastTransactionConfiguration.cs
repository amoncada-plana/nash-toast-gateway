using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Plana.Toast.Gateway.Infrastructure.Persistence;

/// <summary>Table <c>toast_transaction</c> (ledger-schema-proposal.md §2.1).</summary>
internal sealed class ToastTransactionConfiguration : IEntityTypeConfiguration<ToastTransactionRow>
{
    public void Configure(EntityTypeBuilder<ToastTransactionRow> builder)
    {
        builder.ToTable(LedgerNames.ToastTransactionTable, t =>
            t.HasCheckConstraint("ck_toast_transaction_status", "status IN ('PROCESSING', 'COMPLETED')"));

        builder.HasKey(r => r.Id).HasName("pk_toast_transaction");
        builder.Property(r => r.Id).HasColumnName("id").UseIdentityAlwaysColumn();
        builder.Property(r => r.ToastTransactionGuid).HasColumnName("toast_transaction_guid").HasMaxLength(100);
        builder.Property(r => r.TransactionType).HasColumnName("transaction_type").HasMaxLength(40);
        builder.Property(r => r.PropertyId).HasColumnName("property_id").HasMaxLength(32);
        builder.Property(r => r.RestaurantExternalId).HasColumnName("restaurant_external_id").HasMaxLength(100);
        builder.Property(r => r.IdentifierHash).HasColumnName("identifier_hash");
        builder.Property(r => r.IdentifierHashKeyId).HasColumnName("identifier_hash_key_id").HasMaxLength(16);
        builder.Property(r => r.ProviderKey).HasColumnName("provider_key").HasMaxLength(12);
        builder.Property(r => r.ProviderPlayerId).HasColumnName("provider_player_id").HasMaxLength(50);
        builder.Property(r => r.OrderGuid).HasColumnName("order_guid").HasMaxLength(100);
        builder.Property(r => r.CheckGuid).HasColumnName("check_guid").HasMaxLength(100);
        builder.Property(r => r.CheckNumber).HasColumnName("check_number").HasMaxLength(50);
        builder.Property(r => r.ReversedTransactionGuid).HasColumnName("reversed_transaction_guid").HasMaxLength(100);
        builder.Property(r => r.Status).HasColumnName("status").HasMaxLength(12);
        builder.Property(r => r.ResponseHttpStatus).HasColumnName("response_http_status");
        builder.Property(r => r.ResponseBody).HasColumnName("response_body");
        builder.Property(r => r.ReceivedAt).HasColumnName("received_at");
        builder.Property(r => r.CompletedAt).HasColumnName("completed_at");

        // D-05: one row per Toast-Transaction-GUID and type, also across processes.
        builder.HasIndex(r => new { r.ToastTransactionGuid, r.TransactionType }).IsUnique().HasDatabaseName(LedgerNames.ToastTransactionKey);
        builder.HasIndex(r => r.CheckGuid).HasDatabaseName("ix_toast_transaction_check_guid");
    }
}
