namespace Plana.Toast.Gateway.Application.Configuration;

/// <summary>Source of per-property settings. Callers do not know where they are stored (D-40).</summary>
public interface IPropertySettingsProvider
{
    /// <summary>The property of a Toast restaurant, or null when the restaurant is not on the allow-list.</summary>
    ValueTask<PropertySettings?> FindByRestaurantAsync(string restaurantExternalId, CancellationToken cancellationToken);

    /// <summary>Every allowed restaurant with its property, e.g. for the menu sync.</summary>
    ValueTask<IReadOnlyList<RestaurantSettings>> ListRestaurantsAsync(CancellationToken cancellationToken);
}
