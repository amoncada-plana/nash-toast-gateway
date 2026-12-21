using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Loyalty;

/// <summary>How an error is answered. A null status means HTTP 500 with no body (T-08).</summary>
public readonly record struct LoyaltyErrorReply(int HttpStatus, LoyaltyTransactionStatus? Status);
