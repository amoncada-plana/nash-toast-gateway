using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;

namespace Plana.Toast.Gateway.Application.Ports.PlayerSystem;

/// <summary>
/// Posts value to a player account (D-18 §5), resolved per property by system key. Every posting is idempotent by
/// <see cref="PostingRequest.IdempotencyKey"/>. Implementations never re-send a posting whose outcome is unknown (D-46)
/// and never throw for timeouts or errors of the player system; they throw only when the caller cancels.
/// </summary>
public interface IValuePosting
{
    /// <summary>
    /// Takes value from the account. Success: posted now, or posted before with the same key
    /// (<see cref="Posting.IsDuplicate"/>). Failures: <see cref="PostingErrors.Refused"/> and
    /// <see cref="PostingErrors.NotSent"/> (nothing posted), or <see cref="PostingErrors.OutcomeUnknown"/>: the caller must
    /// look the posting up with <see cref="FindPostingAsync"/>.
    /// </summary>
    Task<Result<Posting>> DebitAsync(PostingRequest request, PropertySettings property, CancellationToken cancellationToken);

    /// <summary>
    /// Finds a posting by its idempotency key. Success: found, or <see cref="PostingLookup.NotPosted"/> when the player
    /// system confirms nothing was posted. Failure (<see cref="PlayerErrors.SystemUnavailable"/>): still unknown.
    /// </summary>
    Task<Result<PostingLookup>> FindPostingAsync(PostingReference reference, PropertySettings property, CancellationToken cancellationToken);
}
