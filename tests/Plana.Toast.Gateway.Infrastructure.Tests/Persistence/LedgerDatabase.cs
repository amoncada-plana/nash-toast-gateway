using Microsoft.EntityFrameworkCore;

using Npgsql;

using Plana.Toast.Gateway.Infrastructure.Persistence;

namespace Plana.Toast.Gateway.Infrastructure.Tests.Persistence;

/// <summary>
/// A throwaway PostgreSQL database with the migrations applied, dropped at the end. Set the environment variable
/// <c>GATEWAY_TEST_DB</c> to a connection string for a user that may create databases (e.g. the local DEV server);
/// without it the database tests are skipped. Never point it at a shared server.
/// </summary>
public sealed class LedgerDatabase : IAsyncLifetime
{
    public const string EnvironmentVariable = "GATEWAY_TEST_DB";

    private readonly string? _server = Environment.GetEnvironmentVariable(EnvironmentVariable);
    private readonly string _name = $"gateway_test_{Guid.NewGuid():N}";

    /// <summary>Connection string of the throwaway database; null when the tests are skipped.</summary>
    public string? ConnectionString { get; private set; }

    public async ValueTask InitializeAsync()
    {
        if (string.IsNullOrWhiteSpace(_server))
        {
            return;
        }

        await using (var connection = new NpgsqlConnection(_server))
        {
            await connection.OpenAsync().ConfigureAwait(false);
            await using var command = new NpgsqlCommand($"CREATE DATABASE \"{_name}\"", connection);
            await command.ExecuteNonQueryAsync().ConfigureAwait(false);
        }

        ConnectionString = new NpgsqlConnectionStringBuilder(_server) { Database = _name, Pooling = false }.ConnectionString;
        await using var db = CreateContext();
        await db.Database.MigrateAsync().ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        if (ConnectionString is null)
        {
            return;
        }

        await using var connection = new NpgsqlConnection(_server);
        await connection.OpenAsync().ConfigureAwait(false);
        await using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{_name}\" WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync().ConfigureAwait(false);
    }

    /// <summary>A new context; skips the calling test when no test server is configured.</summary>
    public GatewayDbContext CreateContext()
    {
        if (ConnectionString is null)
        {
            Assert.Skip($"Set {EnvironmentVariable} to run the database tests.");
        }

        return new GatewayDbContext(new DbContextOptionsBuilder<GatewayDbContext>().UseNpgsql(ConnectionString).Options);
    }
}
