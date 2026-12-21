namespace Plana.Toast.Gateway.Infrastructure.Security;

/// <summary>Key ring of the opaque player token (D-30, D-42).</summary>
public sealed class PlayerTokenOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "PlayerToken";

    /// <summary>Id of the key that signs new tokens.</summary>
    public string CurrentKeyId { get; set; } = string.Empty;

    /// <summary>Keys by id (1–8 letters or digits; the id is visible in the token).</summary>
    public IDictionary<string, PlayerTokenKey> Keys { get; } = new Dictionary<string, PlayerTokenKey>(StringComparer.Ordinal);
}
