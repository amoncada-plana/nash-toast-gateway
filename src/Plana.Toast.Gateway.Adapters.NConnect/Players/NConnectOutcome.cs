namespace Plana.Toast.Gateway.Adapters.NConnect.Players;

/// <summary>Outcome of an nConnect read.</summary>
internal enum NConnectOutcome
{
    /// <summary>Timeout, open circuit, no token, HTTP error or a body the gateway does not know.</summary>
    Unavailable,

    /// <summary>nConnect answered that nothing matches.</summary>
    NotFound,

    /// <summary>The value was read.</summary>
    Found,
}
