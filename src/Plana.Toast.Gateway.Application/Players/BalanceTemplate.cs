using System.Globalization;
using System.Text.RegularExpressions;

using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Application.Players;

/// <summary>
/// Renders the balance summary from a per-property template (D-11), e.g.
/// <c>Comp {Comp} · Points {Points} (≈ {PointsAsDollars})</c>.
/// </summary>
public static partial class BalanceTemplate
{
    /// <summary>Longest template accepted. Toast documents no limit for <c>userMessage</c>; this is a gateway limit.</summary>
    public const int MaxLength = 200;

    /// <summary>The promo placeholder; needs a configured promo account type.</summary>
    public const string PromoPlaceholder = "{Promo}";

    private const string NotAvailable = "n/a";

    private static readonly CultureInfo UsCulture = CultureInfo.GetCultureInfo("en-US");

    /// <summary>Returns why a template is not usable, or null when it is valid.</summary>
    public static string? Validate(string? template)
    {
        if (string.IsNullOrWhiteSpace(template))
        {
            return "is required.";
        }

        if (template.Length > MaxLength)
        {
            return $"must be at most {MaxLength} characters.";
        }

        var unknown = Placeholder().Matches(template).FirstOrDefault(m => !IsKnown(m.Value));
        if (unknown is not null)
        {
            return $"contains the unknown placeholder '{unknown.Value}'.";
        }

        return Placeholder().Replace(template, string.Empty).AsSpan().IndexOfAny('{', '}') >= 0
            ? "contains an unmatched brace."
            : null;
    }

    /// <summary>Fills in the placeholders. Amounts are what the player can spend: never negative, rounded down.</summary>
    public static string Render(string template, PlayerSnapshot player)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentNullException.ThrowIfNull(player);

        return Placeholder().Replace(template, match => match.Value switch
        {
            "{Points}" => FormatPoints(player),
            "{PointsAsDollars}" => player.PointsPerDollar is { } rate
                ? FormatMoney(PointsConversion.ToDollars(PointsConversion.Spendable(player.Points), rate))
                : NotAvailable,
            "{Comp}" => FormatMoney(PointsConversion.SpendableDollars(player.Comps)),
            PromoPlaceholder => FormatMoney(PointsConversion.SpendableDollars(player.Promo)),
            _ => match.Value,
        });
    }

    /// <summary>Points with thousands separators, e.g. <c>12,500</c>.</summary>
    public static string FormatPoints(PlayerSnapshot player)
    {
        ArgumentNullException.ThrowIfNull(player);
        return PointsConversion.Spendable(player.Points).Value.ToString("N0", UsCulture);
    }

    private static string FormatMoney(Money money) => money.Amount.ToString("$#,##0.00", UsCulture);

    private static bool IsKnown(string placeholder) =>
        placeholder is "{Points}" or "{PointsAsDollars}" or "{Comp}" or PromoPlaceholder;

    [GeneratedRegex(@"\{[^{}]*\}", RegexOptions.CultureInvariant)]
    private static partial Regex Placeholder();
}
