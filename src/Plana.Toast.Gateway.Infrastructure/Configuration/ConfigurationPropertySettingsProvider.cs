using System.Collections.Frozen;

using Microsoft.Extensions.Options;

using Plana.Toast.Gateway.Application.Configuration;

namespace Plana.Toast.Gateway.Infrastructure.Configuration;

/// <summary>Serves per-property settings from configuration files, read once at startup (D-40).</summary>
internal sealed class ConfigurationPropertySettingsProvider(IOptions<PropertiesOptions> options) : IPropertySettingsProvider
{
    private readonly FrozenDictionary<string, PropertySettings> _byRestaurant = options.Value.Properties
        .Select(p => (p.Value.RestaurantExternalIds, Settings: ToSettings(p.Key, p.Value)))
        .SelectMany(p => p.RestaurantExternalIds.Select(r => KeyValuePair.Create(r, p.Settings)))
        .ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    public ValueTask<PropertySettings?> FindByRestaurantAsync(string restaurantExternalId, CancellationToken cancellationToken) =>
        ValueTask.FromResult(_byRestaurant.GetValueOrDefault(restaurantExternalId));

    public ValueTask<IReadOnlyList<RestaurantSettings>> ListRestaurantsAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<RestaurantSettings>>(
            [.. _byRestaurant.OrderBy(r => r.Key, StringComparer.OrdinalIgnoreCase).Select(r => new RestaurantSettings(r.Key, r.Value))]);

    // Required values were checked by PropertiesOptionsValidator.
    private static PropertySettings ToSettings(string id, PropertyEntry entry) => new()
    {
        Id = id,
        PlayerSystem = entry.PlayerSystem!,
        KeyedAccountNumberAllowed = entry.KeyedAccountNumberAllowed!.Value,
        PointsAccountType = entry.PointsAccountType!,
        CompsAccountType = entry.CompsAccountType!,
        DebitTransactionType = entry.DebitTransactionType!,
        PointsEligibleTag = entry.PointsEligibleTag!.Trim(),
        CompsEligibleTag = entry.CompsEligibleTag!.Trim(),
        PromoAccountType = entry.PromoAccountType,
        BalanceDisplayTemplate = entry.BalanceDisplayTemplate!,
        PointsLimits = ToLimits(entry.Limits?.Points),
        CompsLimits = ToLimits(entry.Limits?.Comps),
    };

    private static AccountLimits ToLimits(AccountLimitsEntry? entry) => entry is null
        ? AccountLimits.None
        : new AccountLimits
        {
            Default = new AccountLimit(entry.PerTransaction, entry.Daily),
            ByRank = entry.Ranks.ToFrozenDictionary(
                r => r.Key.Trim(), r => new AccountLimit(r.Value.PerTransaction, r.Value.Daily), StringComparer.OrdinalIgnoreCase),
        };
}
