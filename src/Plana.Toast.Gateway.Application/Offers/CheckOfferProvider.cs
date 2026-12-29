using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Loyalty;
using Plana.Toast.Gateway.Application.Players;
using Plana.Toast.Gateway.Application.Ports.Menus;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Offers;

/// <summary>
/// The points and comps offers of LOYALTY_INQUIRE (D-38; UC-02, UC-03), and the verdict on the redemptions Toast sends back
/// with it (T-45). Each offer is a check-level discount whose amount is the lowest of the eligible total (D-50), what the
/// player can spend (D-33, D-36) and the limits (D-48, D-49), less the other kind's redemption already on the check.
/// Reads no cache for balances: the lookup that identified the player just read them.
/// </summary>
public sealed class CheckOfferProvider(IMenuEligibilitySource menus, IOfferLimitSource limits) : ILoyaltyOfferProvider
{
    /// <summary>Rejection text: not one of our offers, no amount, or nothing can be offered now.</summary>
    public const string NotAvailable = "Offer not available.";

    /// <summary>Rejection text: the same offer is on the check twice.</summary>
    public const string AlreadyApplied = "This offer is already on the check.";

    /// <summary>Rejection text: the check, balance or limit changed and the amount is now too high (UC-02 A3).</summary>
    public const string TooHigh = "The amount is more than the offer allows now.";

    /// <inheritdoc />
    public async Task<LoyaltyOffers> GetOffersAsync(IdentifiedPlayer player, LoyaltyRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentNullException.ThrowIfNull(request);

        var information = request.Transaction.CheckTransactionInformation;
        var submitted = information?.Redemptions ?? [];

        // A name / phone / email search never pays (D-20, D-38): only swipe, scan or keyed account number.
        if (player.Method == PlayerLookupMethod.Search || information?.Check is not { } check)
        {
            return None(submitted);
        }

        // Menu never read → no offers (D-13).
        var menu = await menus.FindAsync(request.RestaurantExternalId, cancellationToken).ConfigureAwait(false);
        if (menu is null)
        {
            return None(submitted);
        }

        var ours = submitted.Select(r => r.AppliedDiscountGuid).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var pointsBudget = BudgetAsync(player, request, check, menu, ours, PlayerAccountKind.Points, cancellationToken);
        var compsBudget = BudgetAsync(player, request, check, menu, ours, PlayerAccountKind.Comps, cancellationToken);
        var budgets = new Dictionary<PlayerAccountKind, Budget?>
        {
            [PlayerAccountKind.Points] = await pointsBudget.ConfigureAwait(false),
            [PlayerAccountKind.Comps] = await compsBudget.ConfigureAwait(false),
        };

        // Toast sends the redemptions already on the check (T-45): keep those still valid, in the order sent.
        var accepted = new Dictionary<PlayerAccountKind, Money>();
        var applied = new List<AcceptedRedemption>();
        var rejected = new List<RejectedRedemption>();
        foreach (var redemption in submitted)
        {
            var reason = Judge(redemption, budgets, accepted, out var kind, out var amount);
            if (reason is null)
            {
                accepted[kind] = amount;
                applied.Add(new AcceptedRedemption(redemption, kind, amount, budgets[kind]!.Eligible));
            }
            else
            {
                rejected.Add(new RejectedRedemption { Redemption = redemption, Message = reason });
            }
        }

        var offers = new List<Offer>();
        foreach (var kind in OfferKinds.All)
        {
            var amount = Amount(budgets[kind], accepted.GetValueOrDefault(OfferKinds.Other(kind)));
            if (amount > Money.Zero)
            {
                offers.Add(new Offer
                {
                    Identifier = OfferKinds.Identifier(kind),
                    Name = OfferKinds.Name(kind),
                    Applicable = true,
                    SelectionType = OfferSelectionType.Check,
                    Amount = amount.Amount,
                });
            }
        }

        // D-32: 0 only when nothing is offered; otherwise room for both offers.
        return new LoyaltyOffers(
            offers,
            MaxRedemptions: offers.Count,
            Applied: applied.Count > 0 ? [.. applied.Select(a => a.Redemption)] : null,
            Rejected: rejected.Count > 0 ? rejected : null)
        {
            Accepted = applied,
        };
    }

    private static string? Judge(
        Redemption redemption,
        Dictionary<PlayerAccountKind, Budget?> budgets,
        Dictionary<PlayerAccountKind, Money> accepted,
        out PlayerAccountKind kind,
        out Money amount)
    {
        amount = Money.Zero;
        if (OfferKinds.Find(redemption.Identifier) is not { } found)
        {
            kind = default;
            return NotAvailable;
        }

        kind = found;
        if (accepted.ContainsKey(kind))
        {
            return AlreadyApplied;
        }

        var allowed = Amount(budgets[kind], accepted.GetValueOrDefault(OfferKinds.Other(kind)));
        if (redemption.Amount is not { } requested || requested <= 0m || allowed <= Money.Zero)
        {
            return NotAvailable;
        }

        // Compared as sent, so a fraction of a cent over is never rounded into range.
        if (requested > allowed.Amount)
        {
            return TooHigh;
        }

        amount = Money.FromDollars(requested);
        return null;
    }

    private static Money Amount(Budget? budget, Money otherOffer) =>
        budget is null
            ? Money.Zero
            : OfferAmount.Calculate(budget.Eligible, budget.Available, otherOffer, budget.Limits.RemainingToday, budget.Limits.PerTransaction);

    /// <summary>What one kind could pay before the other kind is subtracted; null when that kind cannot be offered.</summary>
    private async Task<Budget?> BudgetAsync(
        IdentifiedPlayer player,
        LoyaltyRequest request,
        Check check,
        MenuEligibility menu,
        IReadOnlySet<string> ours,
        PlayerAccountKind kind,
        CancellationToken cancellationToken)
    {
        var available = Available(player.Snapshot, kind);
        if (available <= Money.Zero)
        {
            return null;
        }

        var eligible = EligibleTotal.Calculate(check, menu, kind, ours);
        if (eligible <= Money.Zero)
        {
            return null;
        }

        var limit = await limits.GetAsync(player, request.Property, kind, cancellationToken).ConfigureAwait(false);
        return limit.IsSuccess ? new Budget(eligible, available, limit.Value) : null;
    }

    /// <summary>What the player can spend, in dollars, rounded down (D-33, D-36); zero when the account cannot pay.</summary>
    private static Money Available(PlayerSnapshot snapshot, PlayerAccountKind kind)
    {
        var account = kind == PlayerAccountKind.Points ? snapshot.Points : snapshot.Comps;
        if (account is null || account.IsFrozen || account.IsPinProtected)
        {
            return Money.Zero;
        }

        if (kind == PlayerAccountKind.Comps)
        {
            return PointsConversion.SpendableDollars(account);
        }

        // No valid rate read yet → no points offer, never a guessed one (D-33).
        return snapshot.PointsPerDollar is { } rate && PointsConversion.IsValidRate(rate)
            ? PointsConversion.ToDollars(PointsConversion.Spendable(account), rate)
            : Money.Zero;
    }

    private static LoyaltyOffers None(IReadOnlyList<Redemption> submitted) =>
        new([], MaxRedemptions: 0, Rejected: LoyaltyResponses.RejectAll(submitted));

    private sealed record Budget(Money Eligible, Money Available, OfferLimits Limits);
}
