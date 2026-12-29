namespace Plana.Toast.Gateway.Infrastructure.Toast;

/// <summary>Authentication spec, schema <c>AuthenticationRequest</c> (T-58).</summary>
internal sealed record ToastLoginRequest(string ClientId, string ClientSecret, string UserAccessType)
{
    /// <summary>The only access type for an API client (T-58).</summary>
    public const string MachineClient = "TOAST_MACHINE_CLIENT";

    /// <inheritdoc />
    public override string ToString() => nameof(ToastLoginRequest); // Never print the secret.
}
