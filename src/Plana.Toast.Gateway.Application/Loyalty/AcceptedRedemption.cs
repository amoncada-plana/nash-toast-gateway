using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Loyalty;

/// <summary>A submitted redemption the offer rules accept, and what LOYALTY_REDEEM posts for it.</summary>
/// <param name="Redemption">The redemption as Toast sent it.</param>
/// <param name="Kind">Points or comps.</param>
/// <param name="Amount">Dollars to debit, as Toast sent them.</param>
/// <param name="EligibleTotal">Eligible total of the check for this kind, kept in the ledger (D-43).</param>
public sealed record AcceptedRedemption(Redemption Redemption, PlayerAccountKind Kind, Money Amount, Money EligibleTotal);
