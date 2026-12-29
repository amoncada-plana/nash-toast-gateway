namespace Plana.Toast.Gateway.Infrastructure.Toast;

/// <summary>Menus spec, schema <c>Menu</c> (T-59).</summary>
internal sealed class ToastMenuDto
{
    public string? Guid { get; set; }

    public string? Name { get; set; }

    public List<ToastMenuGroupDto>? MenuGroups { get; set; }
}
