using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

using Microsoft.Extensions.Options;

using Npgsql;

using Plana.Toast.Gateway.Application.Ledger;

namespace Plana.Toast.Gateway.Infrastructure.Persistence;

/// <summary>
/// The per-check lock (D-28) as a PostgreSQL transaction-level advisory lock, so it also holds across IIS worker processes.
/// Each lock has its own connection and transaction; ending the transaction releases it, also when the connection is closed
/// after an error. Touches no table, so it needs no schema.
/// </summary>
internal sealed class PostgresCheckLock(IOptions<GatewayDatabaseOptions> options) : ICheckLock
{
    private static readonly byte[] Namespace = Encoding.UTF8.GetBytes("toast-check-lock:");

    public async Task<IAsyncDisposable> AcquireAsync(string checkKey, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(checkKey);

        var connection = new NpgsqlConnection(options.Value.ConnectionString);
        NpgsqlTransaction? transaction = null;
        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = new NpgsqlCommand("SELECT pg_advisory_xact_lock($1)", connection, transaction);
            command.Parameters.Add(new NpgsqlParameter { Value = KeyOf(checkKey) });

            // Waits for the holder; cancelling the token cancels the wait on the server.
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            return new Held(connection, transaction);
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync().ConfigureAwait(false);
            }

            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>A 64-bit lock key: the first bytes of SHA-256 over a fixed prefix and the check key.</summary>
    internal static long KeyOf(string checkKey) =>
        BinaryPrimitives.ReadInt64BigEndian(SHA256.HashData([.. Namespace, .. Encoding.UTF8.GetBytes(checkKey)]));

    private sealed class Held(NpgsqlConnection connection, NpgsqlTransaction transaction) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            try
            {
                // Nothing was written: rolling back only ends the transaction, which releases the lock.
                await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
            }
            finally
            {
                await transaction.DisposeAsync().ConfigureAwait(false);
                await connection.DisposeAsync().ConfigureAwait(false);
            }
        }
    }
}
