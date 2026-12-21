using Plana.Toast.Gateway.Application.Common;

namespace Plana.Toast.Gateway.Application.Loyalty;

/// <summary>Request-level failures of the loyalty endpoint. Messages are for logs only (D-22).</summary>
public static class LoyaltyErrors
{
    public static readonly Error InvalidApiKey = new("auth.invalid_key", "The API key is missing or invalid.");
    public static readonly Error UnknownRestaurant = new("restaurant.unknown", "The restaurant is not on the allow-list.");
    public static readonly Error UnsupportedType = new("request.unsupported_type", "The transaction type is unknown or not supported.");
    public static readonly Error InvalidRequest = new("request.invalid", "The request is not valid.");
    public static readonly Error TransactionNotFound = new("transaction.not_found", "The transaction to reverse does not exist.");
    public static readonly Error SignupNotSupported = new("signup.not_supported", "Enrollment happens at the Players Club.");
}
