namespace Plana.Toast.Gateway.Application.Configuration;

/// <summary>A Toast restaurant on the allow-list and the property it belongs to.</summary>
/// <param name="RestaurantExternalId">Toast-Restaurant-External-ID.</param>
/// <param name="Property">Its property.</param>
public sealed record RestaurantSettings(string RestaurantExternalId, PropertySettings Property);
