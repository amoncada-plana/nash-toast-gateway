using Plana.Toast.Gateway.Application.Ports.Menus;

namespace Plana.Toast.Gateway.Infrastructure.Toast;

/// <summary>
/// Turns Toast's nested menus into one row per item and the group that directly holds it, with the tag names of the item,
/// that group and every parent group (ledger-schema-proposal.md §3.2). A check selection names that same group
/// (<c>itemGroup.guid</c>, T-57). Items or groups without a GUID cannot be matched and are skipped.
/// </summary>
internal static class ToastMenuFlattener
{
    public static ToastMenu Flatten(ToastMenusResponse response)
    {
        var items = new List<MenuItemTags>();
        foreach (var group in (response.Menus ?? []).SelectMany(m => m.MenuGroups ?? []))
        {
            Walk(group, [], items);
        }

        return new ToastMenu(response.LastUpdated, items);
    }

    private static void Walk(ToastMenuGroupDto group, IReadOnlyList<string> inherited, List<MenuItemTags> items)
    {
        var tags = Merge(inherited, group.ItemTags);
        if (!string.IsNullOrWhiteSpace(group.Guid))
        {
            foreach (var item in (group.MenuItems ?? []).Where(i => !string.IsNullOrWhiteSpace(i.Guid)))
            {
                items.Add(new MenuItemTags(new MenuItemKey(item.Guid!, group.Guid), item.Name ?? string.Empty, Merge(tags, item.ItemTags)));
            }
        }

        foreach (var child in group.MenuGroups ?? [])
        {
            Walk(child, tags, items);
        }
    }

    private static List<string> Merge(IReadOnlyList<string> inherited, List<ToastItemTagDto>? own) =>
        [.. inherited.Concat((own ?? []).Select(t => t.Name?.Trim()).OfType<string>().Where(n => n.Length > 0))
            .Distinct(StringComparer.OrdinalIgnoreCase)];
}
