namespace Plana.Toast.Gateway.Infrastructure.Toast;

/// <summary>Authentication spec, schema <c>AuthenticationToken</c> (T-58). Only the fields the gateway uses.</summary>
internal sealed class ToastLoginToken
{
    public string? TokenType { get; set; }

    public string? AccessToken { get; set; }

    /// <summary>Seconds.</summary>
    public long? ExpiresIn { get; set; }

    /// <inheritdoc />
    public override string ToString() => nameof(ToastLoginToken); // Never print the token.
}
