using Plana.Toast.Gateway.Application.Common;

namespace Plana.Toast.Gateway.Application.Menus;

/// <summary>What one menu sync did.</summary>
public sealed record MenuSyncResult
{
    private MenuSyncResult()
    {
    }

    /// <summary>Toast's menu has not changed since the stored copy.</summary>
    public static MenuSyncResult Unchanged { get; } = new();

    /// <summary>True when the stored copy was replaced.</summary>
    public bool IsUpdated { get; private init; }

    /// <summary>Number of item rows stored, when updated.</summary>
    public int ItemCount { get; private init; }

    /// <summary>The failure, when the sync failed; the last good copy stays.</summary>
    public Error? Error { get; private init; }

    /// <summary>The copy was replaced.</summary>
    public static MenuSyncResult Updated(int itemCount) => new() { IsUpdated = true, ItemCount = itemCount };

    /// <summary>The sync failed.</summary>
    public static MenuSyncResult Failed(Error error) => new() { Error = error };
}
