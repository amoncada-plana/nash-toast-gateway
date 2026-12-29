namespace Plana.Toast.Gateway.Adapters.NConnect.Postings;

/// <summary>Outcome of one transaction POST.</summary>
internal enum NConnectPostingOutcome
{
    /// <summary>May or may not be posted: timeout, server error, connection lost or an answer the gateway does not know.</summary>
    Unknown,

    /// <summary>Not sent at all: no token or the circuit is open.</summary>
    NotSent,

    /// <summary>nConnect refused it with a business error code: not posted.</summary>
    Refused,

    /// <summary>201: posted now.</summary>
    Created,

    /// <summary>200: posted before with the same ExternalTransactionId.</summary>
    Duplicate,
}
