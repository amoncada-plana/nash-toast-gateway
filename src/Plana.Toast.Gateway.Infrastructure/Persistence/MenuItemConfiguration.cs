using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Plana.Toast.Gateway.Infrastructure.Persistence;

/// <summary>Table <c>menu_item</c> (ledger-schema-proposal.md §3.2).</summary>
internal sealed class MenuItemConfiguration : IEntityTypeConfiguration<MenuItemRow>
{
    public void Configure(EntityTypeBuilder<MenuItemRow> builder)
    {
        builder.ToTable(MenuNames.MenuItemTable);
        builder.HasKey(r => new { r.RestaurantExternalId, r.ItemGuid, r.GroupGuid }).HasName("pk_menu_item");
        builder.Property(r => r.RestaurantExternalId).HasColumnName("restaurant_external_id").HasMaxLength(MenuNames.GuidLength);
        builder.Property(r => r.ItemGuid).HasColumnName("item_guid").HasMaxLength(MenuNames.GuidLength);
        builder.Property(r => r.GroupGuid).HasColumnName("group_guid").HasMaxLength(MenuNames.GuidLength);
        builder.Property(r => r.Name).HasColumnName("name").HasMaxLength(MenuNames.NameLength);
        builder.Property(r => r.Tags).HasColumnName("tags").HasColumnType("text[]");
    }
}
