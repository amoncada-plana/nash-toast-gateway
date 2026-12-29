namespace Plana.Toast.Gateway.Infrastructure.Toast;

/// <summary>Toast refused or could not answer the login (T-58). The message never holds credentials or tokens.</summary>
public sealed class ToastAuthenticationException : Exception
{
    /// <summary>Creates the exception.</summary>
    public ToastAuthenticationException()
    {
    }

    /// <summary>Creates the exception.</summary>
    public ToastAuthenticationException(string message)
        : base(message)
    {
    }

    /// <summary>Creates the exception.</summary>
    public ToastAuthenticationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
