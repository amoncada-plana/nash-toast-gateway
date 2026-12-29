using Plana.Toast.Gateway.Application.Common;

namespace Plana.Toast.Gateway.Application.Ports.PlayerSystem;

/// <summary>Expected posting failures (D-18 §6). Messages are for logs and contain no player data.</summary>
public static class PostingErrors
{
    /// <summary>The player system answered and refused the posting: nothing was posted.</summary>
    public static readonly Error Refused = new("posting.refused", "The player system refused the posting.");

    /// <summary>The posting was never sent (no token, circuit open): nothing was posted.</summary>
    public static readonly Error NotSent = new("posting.not_sent", "The posting was not sent: player system unavailable.");

    /// <summary>The posting may or may not have been made (timeout, server error): look it up, never send it again (D-46).</summary>
    public static readonly Error OutcomeUnknown = new("posting.outcome_unknown", "The outcome of the posting is unknown.");
}
