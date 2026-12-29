namespace Plana.Toast.Gateway.Infrastructure.Persistence;

/// <summary>Table <c>menu_item</c>: one row per item and menu group (ledger-schema-proposal.md §3.2).</summary>
internal sealed class MenuItemRow
{
    public required string RestaurantExternalId { get; set; }

    public required string ItemGuid { get; set; }

    public required string GroupGuid { get; set; }

    public required string Name { get; set; }

    /// <summary>Tag names of the item, its group and the parent groups.</summary>
    public required List<string> Tags { get; set; }

    /// <inheritdoc />
    public override string ToString() => $"{nameof(MenuItemRow)}({ItemGuid}/{GroupGuid})";
}
