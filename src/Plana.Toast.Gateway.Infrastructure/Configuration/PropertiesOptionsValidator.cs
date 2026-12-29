using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Plana.Toast.Gateway.Application.Players;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Infrastructure.Configuration;

/// <summary>Stops the host at startup when a property setting is missing or invalid (D-40).</summary>
internal sealed class PropertiesOptionsValidator(IServiceProviderIsKeyedService keyedServices) : IValidateOptions<PropertiesOptions>
{
    public ValidateOptionsResult Validate(string? name, PropertiesOptions options)
    {
        var failures = new List<string>();
        var restaurants = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (options.Properties.Count == 0)
        {
            failures.Add("Properties must contain at least one property.");
        }

        foreach (var (id, entry) in options.Properties)
        {
            void Require(string? value, string field)
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    Fail(field, "is required.");
                }
            }

            void Fail(string field, string reason) => failures.Add($"Properties:{id}:{field} {reason}");

            Require(entry.PlayerSystem, nameof(PropertyEntry.PlayerSystem));
            if (!string.IsNullOrWhiteSpace(entry.PlayerSystem)
                && (!keyedServices.IsKeyedService(typeof(IPlayerLookup), entry.PlayerSystem)
                    || !keyedServices.IsKeyedService(typeof(IValuePosting), entry.PlayerSystem)))
            {
                Fail(nameof(PropertyEntry.PlayerSystem), $"'{entry.PlayerSystem}' has no registered adapter.");
            }

            if (entry.RestaurantExternalIds.Count == 0 || entry.RestaurantExternalIds.Any(string.IsNullOrWhiteSpace))
            {
                Fail(nameof(PropertyEntry.RestaurantExternalIds), "needs at least one value and no empty values.");
            }

            foreach (var restaurant in entry.RestaurantExternalIds.Where(r => !string.IsNullOrWhiteSpace(r) && !restaurants.Add(r)))
            {
                Fail(nameof(PropertyEntry.RestaurantExternalIds), $"repeats '{restaurant}'.");
            }

            if (entry.KeyedAccountNumberAllowed is null)
            {
                Fail(nameof(PropertyEntry.KeyedAccountNumberAllowed), "is required.");
            }

            Require(entry.PointsAccountType, nameof(PropertyEntry.PointsAccountType));
            Require(entry.CompsAccountType, nameof(PropertyEntry.CompsAccountType));
            Require(entry.DebitTransactionType, nameof(PropertyEntry.DebitTransactionType));
            Require(entry.PointsEligibleTag, nameof(PropertyEntry.PointsEligibleTag));
            Require(entry.CompsEligibleTag, nameof(PropertyEntry.CompsEligibleTag));

            if (BalanceTemplate.Validate(entry.BalanceDisplayTemplate) is { } reason)
            {
                Fail(nameof(PropertyEntry.BalanceDisplayTemplate), reason);
            }
            else if (entry.BalanceDisplayTemplate!.Contains(BalanceTemplate.PromoPlaceholder, StringComparison.Ordinal))
            {
                Require(entry.PromoAccountType, nameof(PropertyEntry.PromoAccountType));
            }
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
