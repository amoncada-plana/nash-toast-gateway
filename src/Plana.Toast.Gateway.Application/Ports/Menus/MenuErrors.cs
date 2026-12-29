using Plana.Toast.Gateway.Application.Common;

namespace Plana.Toast.Gateway.Application.Ports.Menus;

/// <summary>Expected menu sync failures. The code is stored as <c>menu_sync.last_error</c> (max 50 characters).</summary>
public static class MenuErrors
{
    /// <summary>Toast has no published menu for the restaurant (404, T-59).</summary>
    public static readonly Error NotPublished = new("menu.not_published", "Toast has no published menu for the restaurant.");

    /// <summary>Toast could not be reached, refused the credentials or answered with an error.</summary>
    public static readonly Error Unavailable = new("menu.toast_unavailable", "The Toast menus API is unavailable.");

    /// <summary>The answer could not be read.</summary>
    public static readonly Error InvalidResponse = new("menu.invalid_response", "The Toast menus API answer could not be read.");
}
