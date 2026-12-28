using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Ports.Menus;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Offers;

/// <summary>
/// The part of a check that points or comps may pay (D-13, D-45, D-50), built from documented fields only:
/// <c>preDiscountPrice</c> of the eligible selections, minus the item discounts on them that are not ours, minus every
/// check-level discount that is not ours. Our own discounts are left out, so the total does not move when Toast asks again
/// with our offer applied. Never includes tax; never below zero.
/// </summary>
public static class EligibleTotal
{
    /// <summary>Selection type of a house-account payment, which never counts (D-13).</summary>
    public const string HouseAccountPayBalance = "HOUSE_ACCOUNT_PAY_BALANCE";

    /// <summary>
    /// The eligible total of <paramref name="check"/> for <paramref name="kind"/>. <paramref name="ourDiscountGuids"/> are the
    /// GUIDs of the discounts the gateway's own offers created (the <c>appliedDiscountGuid</c> of the request's redemptions).
    /// </summary>
    public static Money Calculate(
        Check check, MenuEligibility menu, PlayerAccountKind kind, IReadOnlySet<string> ourDiscountGuids)
    {
        ArgumentNullException.ThrowIfNull(check);
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(ourDiscountGuids);

        if (check.Voided is true)
        {
            return Money.Zero;
        }

        var total = 0m;
        foreach (var selection in check.Selections ?? [])
        {
            if (Counts(selection, menu, kind))
            {
                // Modifiers are not added: whether preDiscountPrice includes them is not documented (D-50).
                var gross = selection.PreDiscountPrice ?? 0m;
                total += Math.Max(0m, gross - OtherDiscounts(selection.AppliedDiscounts, ourDiscountGuids));
            }
        }

        // A check-level discount that is not ours is subtracted in full: how Toast spreads it is not documented (D-50).
        total -= OtherDiscounts(check.AppliedDiscounts, ourDiscountGuids);
        return total <= 0m ? Money.Zero : RoundDown(total);
    }

    private static bool Counts(Selection selection, MenuEligibility menu, PlayerAccountKind kind) =>
        selection.Voided is not true
        && selection.Deferred is not true
        && !string.Equals(selection.SelectionType, HouseAccountPayBalance, StringComparison.Ordinal)
        && menu.Counts(kind, selection.Item?.Guid, selection.ItemGroup?.Guid);

    private static decimal OtherDiscounts(IReadOnlyList<AppliedDiscount>? discounts, IReadOnlySet<string> ours) =>
        (discounts ?? [])
            .Where(d => (d.Guid is null || !ours.Contains(d.Guid)) && !IsBeingVoided(d))
            .Sum(d => Math.Max(0m, d.DiscountAmount ?? 0m));

    private static bool IsBeingVoided(AppliedDiscount discount) =>
        discount.ProcessingState is "VOID" or "PENDING_VOID";

    // Never offer a fraction of a cent more than the check allows.
    private static Money RoundDown(decimal dollars) => Money.FromDollars(decimal.Floor(dollars * 100m) / 100m);
}
