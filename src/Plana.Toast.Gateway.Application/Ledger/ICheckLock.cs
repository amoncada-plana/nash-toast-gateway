namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>
/// Serializes the Toast requests that post value on the same check (D-28), also across processes, so the eligible amount of
/// a check is never paid twice by two devices at the same moment.
/// </summary>
public interface ICheckLock
{
    /// <summary>
    /// Waits until no other request holds the lock of <paramref name="checkKey"/>, then holds it until the returned handle is
    /// disposed. Throws <see cref="OperationCanceledException"/> when cancelled while waiting.
    /// </summary>
    Task<IAsyncDisposable> AcquireAsync(string checkKey, CancellationToken cancellationToken);
}
