namespace Plana.Toast.Gateway.Adapters.NConnect.Auth;

/// <summary>The token endpoint failed or returned an unusable token. Messages never include credentials.</summary>
public sealed class NConnectAuthenticationException : Exception
{
    public NConnectAuthenticationException()
    {
    }

    public NConnectAuthenticationException(string message)
        : base(message)
    {
    }

    public NConnectAuthenticationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
