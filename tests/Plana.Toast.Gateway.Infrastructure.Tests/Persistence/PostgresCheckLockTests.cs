using Microsoft.Extensions.Options;

using Plana.Toast.Gateway.Infrastructure.Persistence;

namespace Plana.Toast.Gateway.Infrastructure.Tests.Persistence;

/// <summary>The per-check lock (D-28) against a real PostgreSQL database. Skipped without one, except the key tests.</summary>
public sealed class PostgresCheckLockTests(LedgerDatabase database) : IClassFixture<LedgerDatabase>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public void Key_IsStable_AndDiffersPerCheck()
    {
        Assert.Equal(PostgresCheckLock.KeyOf("check-1"), PostgresCheckLock.KeyOf("check-1"));
        Assert.NotEqual(PostgresCheckLock.KeyOf("check-1"), PostgresCheckLock.KeyOf("check-2"));
    }

    [Fact]
    public async Task SecondHolder_WaitsUntilTheFirstReleases()
    {
        var locks = NewLock();
        var check = Guid.NewGuid().ToString();
        var first = await locks.AcquireAsync(check, Ct);

        var second = locks.AcquireAsync(check, Ct);
        await Task.Delay(300, Ct);
        Assert.False(second.IsCompleted);

        await first.DisposeAsync();
        await using var held = await second.WaitAsync(TimeSpan.FromSeconds(5), Ct);
    }

    [Fact]
    public async Task OtherChecks_DoNotWait()
    {
        var locks = NewLock();
        await using var first = await locks.AcquireAsync(Guid.NewGuid().ToString(), Ct);

        await using var other = await locks.AcquireAsync(Guid.NewGuid().ToString(), Ct).WaitAsync(TimeSpan.FromSeconds(5), Ct);
    }

    [Fact]
    public async Task Waiting_StopsWhenCancelled_AndTheLockStillWorks()
    {
        var locks = NewLock();
        var check = Guid.NewGuid().ToString();
        var first = await locks.AcquireAsync(check, Ct);
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        cancel.CancelAfter(TimeSpan.FromMilliseconds(300));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => locks.AcquireAsync(check, cancel.Token));

        await first.DisposeAsync();
        await using var after = await locks.AcquireAsync(check, Ct).WaitAsync(TimeSpan.FromSeconds(5), Ct);
    }

    private PostgresCheckLock NewLock()
    {
        // Skips the test when no database is configured.
        using (database.CreateContext())
        {
        }

        return new PostgresCheckLock(Options.Create(new GatewayDatabaseOptions { ConnectionString = database.ConnectionString! }));
    }
}
