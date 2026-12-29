namespace Plana.Toast.Gateway.Infrastructure.Toast;

/// <summary>
/// Outbound Toast API client (P1.5.1). Bound to section <c>Toast</c>; <see cref="ClientId"/> and <see cref="ClientSecret"/>
/// come from user-secrets on DEV and the DPAPI file on servers (D-35), never from appsettings.
/// </summary>
public sealed class ToastApiOptions
{
    /// <summary>Configuration section.</summary>
    public const string SectionName = "Toast";

    /// <summary>Toast API host for the environment, ending in <c>/</c>; given by Toast with the credentials.</summary>
    public Uri? BaseUrl { get; set; }

    /// <summary>Client id of the Toast API client (secret store).</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>Client secret of the Toast API client (secret store).</summary>
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>Timeout of one call. Menus can be large and this client never runs on the hot path.</summary>
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>A token this close to its expiry is renewed before use.</summary>
    public TimeSpan RenewBeforeExpiry { get; set; } = TimeSpan.FromMinutes(10);
}
