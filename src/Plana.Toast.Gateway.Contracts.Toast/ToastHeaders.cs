namespace Plana.Toast.Gateway.Contracts.Toast;

/// <summary>
/// HTTP request headers Toast sends to the loyalty endpoint (T-02, T-04).
/// Source: Toast Loyalty Integration API 1.1.0, operation <c>POST /yourendpointname</c>.
/// </summary>
public static class ToastHeaders
{
    /// <summary>Static API key, sent as a bare value (no "Bearer" prefix). Never log it.</summary>
    public const string Authorization = "Authorization";

    /// <summary>Identifies the restaurant (location).</summary>
    public const string RestaurantExternalId = "Toast-Restaurant-External-ID";

    /// <summary>Identifies the transaction; part of the idempotency key.</summary>
    public const string TransactionGuid = "Toast-Transaction-GUID";

    /// <summary>The transaction type.</summary>
    public const string TransactionType = "Toast-Transaction-Type";
}
