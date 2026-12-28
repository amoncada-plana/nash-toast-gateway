namespace Plana.Toast.Gateway.Application.Ports.Menus;

/// <summary>A menu item in one menu group: the same item can sit in several groups with different tags.</summary>
/// <param name="ItemGuid">Toast menu item GUID.</param>
/// <param name="GroupGuid">Toast menu group GUID.</param>
public readonly record struct MenuItemKey(string ItemGuid, string GroupGuid);
