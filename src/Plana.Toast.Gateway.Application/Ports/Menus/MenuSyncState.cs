namespace Plana.Toast.Gateway.Application.Ports.Menus;

/// <summary>Sync state of one restaurant (<c>menu_sync</c>).</summary>
/// <param name="ToastLastUpdated">Toast's <c>lastUpdated</c> of the stored copy.</param>
/// <param name="LastSuccessAt">Last successful read; null = never read, so no offers (D-13).</param>
/// <param name="LastAttemptAt">Last attempt.</param>
/// <param name="LastError">Error code of the last attempt, if it failed.</param>
public sealed record MenuSyncState(string? ToastLastUpdated, DateTimeOffset? LastSuccessAt, DateTimeOffset? LastAttemptAt, string? LastError);
