namespace Plana.Toast.Gateway.Infrastructure.Toast;

/// <summary>Menus spec, schema <c>Restaurant</c> (T-59). Only the fields the gateway uses; every field optional.</summary>
internal sealed class ToastMenusResponse
{
    public string? RestaurantGuid { get; set; }

    public string? LastUpdated { get; set; }

    public List<ToastMenuDto>? Menus { get; set; }
}
