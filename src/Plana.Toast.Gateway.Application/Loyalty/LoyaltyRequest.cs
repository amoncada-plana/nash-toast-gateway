using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Loyalty;

/// <summary>An authenticated, validated loyalty request routed to its property.</summary>
/// <param name="Property">Settings of the property the restaurant belongs to.</param>
/// <param name="RestaurantExternalId">Toast-Restaurant-External-ID header: the restaurant, e.g. to find its menu.</param>
/// <param name="TransactionGuid">Toast-Transaction-GUID header; part of the idempotency key (D-05).</param>
/// <param name="Transaction">The request body.</param>
public sealed record LoyaltyRequest(PropertySettings Property, string RestaurantExternalId, string TransactionGuid, LoyaltyTransaction Transaction);
