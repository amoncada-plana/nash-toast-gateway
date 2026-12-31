namespace Plana.Toast.Gateway.Infrastructure.Configuration;

/// <summary>One property as written in configuration: <c>Properties:&lt;id&gt;</c> (D-18 §4, D-40).</summary>
public sealed class PropertyEntry
{
    /// <summary>Player-system key, e.g. <c>NCONNECT</c>.</summary>
    public string? PlayerSystem { get; set; }

    /// <summary>Toast-Restaurant-External-ID values of the property: the inbound allow-list.</summary>
    public IList<string> RestaurantExternalIds { get; } = [];

    /// <summary>Staff may type the printed number. Required: there is no default.</summary>
    public bool? KeyedAccountNumberAllowed { get; set; }

    /// <summary>Account type code of the points account.</summary>
    public string? PointsAccountType { get; set; }

    /// <summary>Account type code of the comps account.</summary>
    public string? CompsAccountType { get; set; }

    /// <summary>Transaction type code of a debit (nConnect Withdraw <c>"5"</c>).</summary>
    public string? DebitTransactionType { get; set; }

    /// <summary>Toast menu tag name for points-eligible items or groups (D-13).</summary>
    public string? PointsEligibleTag { get; set; }

    /// <summary>Toast menu tag name for comp-eligible items or groups (D-13).</summary>
    public string? CompsEligibleTag { get; set; }

    /// <summary>Account type code of the promo account (optional).</summary>
    public string? PromoAccountType { get; set; }

    /// <summary>Balance summary template (D-11).</summary>
    public string? BalanceDisplayTemplate { get; set; }

    /// <summary>The gateway's own points and comps limits (D-48, D-49); none when left out.</summary>
    public PropertyLimitsEntry? Limits { get; set; }
}
