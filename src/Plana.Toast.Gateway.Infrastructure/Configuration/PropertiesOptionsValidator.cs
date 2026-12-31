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

            // D-49: points in whole points, comps in cents; a limit is positive when set.
            CheckLimits(entry.Limits?.Points, "Limits:Points", wholeUnits: true, Fail);
            CheckLimits(entry.Limits?.Comps, "Limits:Comps", wholeUnits: false, Fail);
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static void CheckLimits(AccountLimitsEntry? limits, string path, bool wholeUnits, Action<string, string> fail)
    {
        if (limits is null)
        {
            return;
        }

        Check(limits.PerTransaction, $"{path}:{nameof(AccountLimitsEntry.PerTransaction)}");
        Check(limits.Daily, $"{path}:{nameof(AccountLimitsEntry.Daily)}");
        foreach (var (rank, values) in limits.Ranks)
        {
            if (string.IsNullOrWhiteSpace(rank))
            {
                fail($"{path}:{nameof(AccountLimitsEntry.Ranks)}", "has an empty rank name.");
                continue;
            }

            Check(values.PerTransaction, $"{path}:{nameof(AccountLimitsEntry.Ranks)}:{rank}:{nameof(AccountLimitEntry.PerTransaction)}");
            Check(values.Daily, $"{path}:{nameof(AccountLimitsEntry.Ranks)}:{rank}:{nameof(AccountLimitEntry.Daily)}");
        }

        void Check(decimal? value, string field)
        {
            if (value is not { } amount)
            {
                return;
            }

            var decimals = wholeUnits ? 0 : 2;
            if (amount <= 0m || decimal.Round(amount, decimals) != amount)
            {
                fail(field, wholeUnits ? "must be a positive whole number of points." : "must be a positive dollar amount in cents.");
            }
        }
    }
}
