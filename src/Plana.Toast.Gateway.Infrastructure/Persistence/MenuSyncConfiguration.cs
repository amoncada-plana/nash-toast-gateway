using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Plana.Toast.Gateway.Infrastructure.Persistence;

/// <summary>Table <c>menu_sync</c> (ledger-schema-proposal.md §3.1).</summary>
internal sealed class MenuSyncConfiguration : IEntityTypeConfiguration<MenuSyncRow>
{
    public void Configure(EntityTypeBuilder<MenuSyncRow> builder)
    {
        builder.ToTable(MenuNames.MenuSyncTable);
        builder.HasKey(r => r.RestaurantExternalId).HasName("pk_menu_sync");
        builder.Property(r => r.RestaurantExternalId).HasColumnName("restaurant_external_id").HasMaxLength(MenuNames.GuidLength);
        builder.Property(r => r.PropertyId).HasColumnName("property_id").HasMaxLength(32);
        builder.Property(r => r.ToastLastUpdated).HasColumnName("toast_last_updated").HasMaxLength(MenuNames.LastUpdatedLength);
        builder.Property(r => r.LastSuccessAt).HasColumnName("last_success_at");
        builder.Property(r => r.LastAttemptAt).HasColumnName("last_attempt_at");
        builder.Property(r => r.LastError).HasColumnName("last_error").HasMaxLength(MenuNames.ErrorLength);
    }
}
