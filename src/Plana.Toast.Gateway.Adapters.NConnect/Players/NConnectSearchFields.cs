namespace Plana.Toast.Gateway.Adapters.NConnect.Players;

/// <summary>
/// The only fields usable in <c>$search</c> (O-38). nConnect ignores an unknown field and returns every player, so no
/// other name may be used.
/// </summary>
internal static class NConnectSearchFields
{
    public const string CardSwipe = "CardSwipe";
    public const string PrintedNumber = "IdPrintedOnCard";
    public const string FirstName = "FirstName";
    public const string LastName = "LastName";
    public const string Phone = "Phone";
    public const string Email = "Email";
}
