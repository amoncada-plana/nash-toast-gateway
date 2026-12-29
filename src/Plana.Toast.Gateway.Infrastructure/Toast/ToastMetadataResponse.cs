namespace Plana.Toast.Gateway.Infrastructure.Toast;

/// <summary>Menus spec, schema <c>Metadata</c> (T-59).</summary>
internal sealed class ToastMetadataResponse
{
    public string? RestaurantGuid { get; set; }

    public string? LastUpdated { get; set; }
}
