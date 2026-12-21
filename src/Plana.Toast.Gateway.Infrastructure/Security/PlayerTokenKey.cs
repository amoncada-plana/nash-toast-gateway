namespace Plana.Toast.Gateway.Infrastructure.Security;

/// <summary>One version of the player-token key.</summary>
public sealed class PlayerTokenKey
{
    /// <summary>32 random bytes in Base64. Secret: user-secrets on DEV, DPAPI file on servers (D-35). Never log it.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>Set on a replaced key: its tokens are accepted until then, one business day after rotation (D-30).</summary>
    public DateTimeOffset? AcceptUntil { get; set; }
}
