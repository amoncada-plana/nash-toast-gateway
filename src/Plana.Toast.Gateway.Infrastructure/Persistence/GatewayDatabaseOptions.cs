namespace Plana.Toast.Gateway.Infrastructure.Persistence;

/// <summary>
/// Connection to the gateway database. The connection string is a secret (D-35): user-secrets on DEV, DPAPI file on
/// servers. Never log it.
/// </summary>
public sealed class GatewayDatabaseOptions
{
    /// <summary>Configuration key of the connection string.</summary>
    public const string ConnectionStringKey = "ConnectionStrings:Gateway";

    /// <summary>Npgsql connection string.</summary>
    public string ConnectionString { get; set; } = string.Empty;
}
