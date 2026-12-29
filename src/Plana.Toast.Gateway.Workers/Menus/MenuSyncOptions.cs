namespace Plana.Toast.Gateway.Workers.Menus;

/// <summary>Menu sync job (P1.5.2). Section <c>MenuSync</c>.</summary>
public sealed class MenuSyncOptions
{
    /// <summary>Configuration section.</summary>
    public const string SectionName = "MenuSync";

    /// <summary>Off until the Toast API credentials and host are configured (P1.5.1). Off = no Toast call at all.</summary>
    public bool Enabled { get; set; }

    /// <summary>Time between two runs. Each run asks <c>/metadata</c> per restaurant and reads <c>/menus</c> only on a change.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(15);
}
