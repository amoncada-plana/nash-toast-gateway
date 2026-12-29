namespace Plana.Toast.Gateway.Infrastructure.Toast;

/// <summary>Authentication spec, schema <c>AuthenticationResponse</c> (T-58). Every field optional.</summary>
internal sealed class ToastLoginResponse
{
    public ToastLoginToken? Token { get; set; }

    public string? Status { get; set; }
}
