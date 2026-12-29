namespace Plana.Toast.Gateway.Infrastructure.Toast;

/// <summary>Menus spec, schema <c>MenuItem</c> (T-59). Only the fields the gateway uses.</summary>
internal sealed class ToastMenuItemDto
{
    public string? Guid { get; set; }

    public string? Name { get; set; }

    public List<ToastItemTagDto>? ItemTags { get; set; }
}
