namespace Plana.Toast.Gateway.Infrastructure.Persistence;

/// <summary>Database names and column lengths of the menu tables (ledger-schema-proposal.md Part 2).</summary>
internal static class MenuNames
{
    public const string MenuSyncTable = "menu_sync";
    public const string MenuItemTable = "menu_item";

    public const int GuidLength = 100;
    public const int NameLength = 255;
    public const int LastUpdatedLength = 40;
    public const int ErrorLength = 50;
}
