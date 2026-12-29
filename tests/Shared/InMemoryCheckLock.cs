using System.Collections.Concurrent;

using Plana.Toast.Gateway.Application.Ledger;

namespace Plana.Toast.Gateway.Tests.Shared;

/// <summary>Per-check lock within one process. Linked into the test projects that need it.</summary>
internal sealed class InMemoryCheckLock : ICheckLock
{
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new(StringComparer.Ordinal);
    private readonly ConcurrentQueue<string> _acquired = new();

    /// <summary>Keys locked so far, in order.</summary>
    public IReadOnlyList<string> Acquired => [.. _acquired];

    public async Task<IAsyncDisposable> AcquireAsync(string checkKey, CancellationToken cancellationToken)
    {
        var gate = _locks.GetOrAdd(checkKey, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        _acquired.Enqueue(checkKey);
        return new Held(gate);
    }

    private sealed class Held(SemaphoreSlim gate) : IAsyncDisposable
    {
        public ValueTask DisposeAsync()
        {
            gate.Release();
            return ValueTask.CompletedTask;
        }
    }
}
