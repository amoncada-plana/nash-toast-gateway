namespace Plana.Toast.Gateway.Application.Ports.Menus;

/// <summary>
/// One menu item in one menu group, with the tag names of the item, its group and the parent groups
/// (ledger-schema-proposal.md §3.2).
/// </summary>
/// <param name="Key">Item and group GUIDs.</param>
/// <param name="Name">Item name, for reports and support.</param>
/// <param name="Tags">Tag names, without duplicates.</param>
public sealed record MenuItemTags(MenuItemKey Key, string Name, IReadOnlyList<string> Tags);
