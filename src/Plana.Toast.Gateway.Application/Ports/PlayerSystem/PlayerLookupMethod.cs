namespace Plana.Toast.Gateway.Application.Ports.PlayerSystem;

/// <summary>How staff identified the player. Balances are returned only for a card or a keyed number (D-20).</summary>
public enum PlayerLookupMethod
{
    /// <summary>Card swipe or scan.</summary>
    Card = 1,

    /// <summary>Printed account number typed by staff.</summary>
    KeyedNumber = 2,

    /// <summary>Name, phone or email search: balances are never shown.</summary>
    Search = 3,
}
