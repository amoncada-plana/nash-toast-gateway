namespace Plana.Toast.Gateway.Application.Players;

/// <summary>
/// Creates and reads the opaque identifier given to Toast instead of a player ID or card number (D-30, D-42).
/// The same content always gives the same token until the key is rotated.
/// </summary>
public interface IPlayerTokenService
{
    /// <summary>True when the value has the form of a gateway token (it may still be invalid).</summary>
    bool IsToken(string value);

    /// <summary>Creates the token.</summary>
    string Protect(PlayerToken token);

    /// <summary>Reads a token; null when it was altered, or its key is unknown or no longer accepted.</summary>
    PlayerToken? Unprotect(string value);
}
