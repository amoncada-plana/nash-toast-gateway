namespace Plana.Toast.Gateway.Adapters.NConnect.Auth;

/// <summary>
/// nConnect authentication settings (nConnect API v1.8.4021, p. 17). All values are issued by Aristocrat at client
/// registration. Secrets come from user-secrets (DEV) or DPAPI-protected configuration (servers), never appsettings.
/// </summary>
public sealed class NConnectOptions
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "NConnect";

    /// <summary>
    /// API base, absolute HTTPS URI ending in <c>/</c>, including the version segment (p. 15, N-05: <c>…/api/vX/</c>).
    /// Resource paths (e.g. <c>PlayerInfo/{id}</c>) are resolved relative to it.
    /// </summary>
    public Uri? BaseUrl { get; set; }

    /// <summary>Authorization (token) endpoint, absolute HTTPS URI provided at registration (p. 17, item #6).</summary>
    public Uri? TokenEndpoint { get; set; }

    /// <summary>Client ID (p. 17, item #2). Sent in the Basic authorization header.</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>Client secret (p. 17, item #3). Sent in the Basic authorization header. Never log it.</summary>
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>Service-account user name (p. 17, <c>username</c> form field).</summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>Service-account password (p. 17, <c>password</c> form field). Never log it.</summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>Scope / realm (p. 17, <c>scope</c> form field).</summary>
    public string Scope { get; set; } = string.Empty;

    /// <summary>
    /// Renew this long before the token expires. Tokens live about 60 s (p. 17 sample: <c>expires_in: 59</c>; real value
    /// is open item O-03), so the default renews at about the halfway point.
    /// </summary>
    public TimeSpan RenewBeforeExpiry { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>Per-call timeout for the token request (CLAUDE.md: nConnect calls ~2 s).</summary>
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(2);
}
