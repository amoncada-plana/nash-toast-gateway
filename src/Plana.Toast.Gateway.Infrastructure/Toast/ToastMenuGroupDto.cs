namespace Plana.Toast.Gateway.Infrastructure.Toast;

/// <summary>Menus spec, schema <c>MenuGroup</c> (T-59): groups nest through <see cref="MenuGroups"/>.</summary>
internal sealed class ToastMenuGroupDto
{
    public string? Guid { get; set; }

    public string? Name { get; set; }

    public List<ToastItemTagDto>? ItemTags { get; set; }

    public List<ToastMenuGroupDto>? MenuGroups { get; set; }

    public List<ToastMenuItemDto>? MenuItems { get; set; }
}
