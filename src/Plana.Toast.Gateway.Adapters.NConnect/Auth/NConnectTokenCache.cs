namespace Plana.Toast.Gateway.Adapters.NConnect.Auth;

/// <summary>
/// Holds the current nConnect token in memory (D-07). Written only by the renewal service; read on the hot path
/// without any network call.
/// </summary>
internal sealed class NConnectTokenCache(TimeProvider timeProvider)
{
    private NConnectAccessToken? _current;

    public void Set(NConnectAccessToken token) => Volatile.Write(ref _current, token);

    /// <summary>Returns the current token when it has not expired yet.</summary>
    public bool TryGetValid(out NConnectAccessToken? token)
    {
        var current = Volatile.Read(ref _current);
        if (current is not null && current.ExpiresAt > timeProvider.GetUtcNow())
        {
            token = current;
            return true;
        }

        token = null;
        return false;
    }
}
