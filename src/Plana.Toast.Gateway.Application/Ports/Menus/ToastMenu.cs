namespace Plana.Toast.Gateway.Application.Ports.Menus;

/// <summary>A restaurant's menu as read from Toast.</summary>
/// <param name="LastUpdated">When the menu was published (<c>lastUpdated</c>), stored to skip unchanged menus.</param>
/// <param name="Items">Every item in every group.</param>
public sealed record ToastMenu(string? LastUpdated, IReadOnlyList<MenuItemTags> Items);
