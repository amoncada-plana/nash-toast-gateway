namespace Plana.Toast.Gateway.Infrastructure.Toast;

/// <summary>A Toast bearer token and when it expires.</summary>
internal sealed record ToastAccessToken(string Value, DateTimeOffset ExpiresAt)
{
    /// <inheritdoc />
    public override string ToString() => $"{nameof(ToastAccessToken)}(expires {ExpiresAt:O})"; // Never print the token.
}
