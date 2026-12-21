namespace Plana.Toast.Gateway.Adapters.NConnect.Players;

/// <summary>Result of an nConnect read. <see cref="Value"/> is set only when the outcome is Found.</summary>
internal readonly record struct NConnectReply<T>(NConnectOutcome Outcome, T? Value)
    where T : class;
