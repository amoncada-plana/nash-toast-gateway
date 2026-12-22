using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>
/// Recognizes repeated Toast requests that post value (D-05). Same GUID and type for the same player: the saved answer.
/// For another player: refused, never posted. A card value and our token for the same person count as the same player.
/// </summary>
public sealed class ToastReplayGuard(ILedgerStore store, IIdentifierHasher hasher)
{
    /// <summary>
    /// Records the request or finds the earlier one. <paramref name="resolvePlayer"/> finds the player of the identifier.
    /// It is called for a new request, and for a repeat only when the identifier differs from the first one, so an exact
    /// repeat needs no player-system call.
    /// </summary>
    public async Task<Result<ReplayDecision>> CheckAsync(
        ToastReplayRequest request, Func<CancellationToken, Task<PlayerRef?>> resolvePlayer, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(resolvePlayer);

        var resolved = new ResolvedOnce(request.Identifier, resolvePlayer);
        var earlier = await store.FindTransactionAsync(request.TransactionGuid, request.TransactionType, cancellationToken).ConfigureAwait(false);
        if (earlier is null)
        {
            var start = await store.StartTransactionAsync(
                ToNew(request, await resolved.GetAsync(cancellationToken).ConfigureAwait(false)), cancellationToken).ConfigureAwait(false);
            if (start.Created)
            {
                return Decide(ReplayOutcome.Process, start.Transaction);
            }

            earlier = start.Transaction; // Recorded at the same moment by a parallel request.
        }

        if (!await IsSamePlayerAsync(request.Identifier, earlier, resolved, cancellationToken).ConfigureAwait(false))
        {
            return Result<ReplayDecision>.Failure(LedgerErrors.PlayerMismatch);
        }

        return Decide(earlier.Status == ToastTransactionStatus.Completed ? ReplayOutcome.Replay : ReplayOutcome.InProgress, earlier);
    }

    private NewToastTransaction ToNew(ToastReplayRequest request, PlayerRef? player) => new()
    {
        TransactionGuid = request.TransactionGuid,
        TransactionType = request.TransactionType,
        PropertyId = request.PropertyId,
        RestaurantExternalId = request.RestaurantExternalId,
        IdentifierHash = request.Identifier is null ? null : hasher.Hash(request.Identifier),
        Player = player,
        OrderGuid = request.OrderGuid,
        CheckGuid = request.CheckGuid,
        CheckNumber = request.CheckNumber,
        ReversedTransactionGuid = request.ReversedTransactionGuid,
    };

    private async Task<bool> IsSamePlayerAsync(
        string? identifier, ToastTransactionRecord earlier, ResolvedOnce resolved, CancellationToken cancellationToken)
    {
        if (identifier is null || earlier.IdentifierHash is null)
        {
            return identifier is null && earlier.IdentifierHash is null;
        }

        if (hasher.Matches(identifier, earlier.IdentifierHash))
        {
            return true;
        }

        var player = await resolved.GetAsync(cancellationToken).ConfigureAwait(false);
        return player is not null && player == earlier.Player;
    }

    private static Result<ReplayDecision> Decide(ReplayOutcome outcome, ToastTransactionRecord transaction) =>
        Result<ReplayDecision>.Success(new ReplayDecision(outcome, transaction));

    /// <summary>Resolves the player at most once per request; no identifier means no player.</summary>
    private sealed class ResolvedOnce(string? identifier, Func<CancellationToken, Task<PlayerRef?>> resolve)
    {
        private bool _done;
        private PlayerRef? _player;

        public async Task<PlayerRef?> GetAsync(CancellationToken cancellationToken)
        {
            if (!_done && identifier is not null)
            {
                _player = await resolve(cancellationToken).ConfigureAwait(false);
            }

            _done = true;
            return _player;
        }
    }
}
