using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>
/// Resolves PENDING ledger entries (D-27, D-46): a posting that timed out, or one left by a crash. Each entry older than the
/// grace period is looked up in the player system by its key, never sent again. Found → POSTED; a Toast debit found this
/// way was answered as rejected, so its discount is not on the check: it is flagged for review, and the safety net returns
/// it (D-29). Confirmed not posted → FAILED <c>NOT_POSTED</c>. Lookup failed → stays PENDING for the next run.
/// </summary>
public sealed class PendingPostingSweeper(
    ILedgerStore ledger, IPropertySettingsProvider properties, IPlayerSystemResolver systems, TimeProvider clock)
{
    /// <summary>Ledger <c>changed_by</c> of the sweeper.</summary>
    public const string Actor = "SWEEPER";

    /// <summary>Ledger reason: the player system confirms nothing was posted with the key.</summary>
    public const string NotPostedReason = "NOT_POSTED";

    /// <summary>Ledger reason: found posted after its request had answered without it.</summary>
    public const string PostedLateReason = "POSTED_LATE";

    /// <summary>Looks up at most <paramref name="maxCount"/> PENDING entries older than <paramref name="gracePeriod"/>.</summary>
    public async Task<SweepResult> SweepAsync(TimeSpan gracePeriod, int maxCount, CancellationToken cancellationToken)
    {
        var pending = await ledger.ListPendingAsync(clock.GetUtcNow() - gracePeriod, maxCount, cancellationToken).ConfigureAwait(false);
        if (pending.Count == 0)
        {
            return SweepResult.Empty;
        }

        var byId = (await properties.ListRestaurantsAsync(cancellationToken).ConfigureAwait(false))
            .Select(r => r.Property)
            .DistinctBy(p => p.Id, StringComparer.Ordinal)
            .ToDictionary(p => p.Id, StringComparer.Ordinal);

        var result = new SweepResult();
        foreach (var entry in pending)
        {
            if (entry.IdempotencyKey is not { } key || entry.ProviderAccountId is not { } account
                || !byId.TryGetValue(entry.PropertyId, out var property))
            {
                result.CannotLookUp.Add(entry.Id);
                continue;
            }

            var found = await systems.GetPosting(entry.Player.PlayerSystem)
                .FindPostingAsync(new PostingReference(entry.Player, account, key), property, cancellationToken)
                .ConfigureAwait(false);
            if (found.IsFailure)
            {
                result.StillUnknown.Add(entry.Id);
                continue;
            }

            var posted = found.Value.Posting;
            var change = await ledger.ChangeStatusAsync(new LedgerStatusChange
            {
                EntryId = entry.Id,
                ExpectedStatus = LedgerEntryStatus.Pending,
                NewStatus = posted is null ? LedgerEntryStatus.Failed : LedgerEntryStatus.Posted,
                Reason = posted is null ? NotPostedReason : PostedLateReason,
                ProviderTransactionId = posted?.TransactionId,
                NeedsReview = posted is not null && entry.Origin == LedgerEntryOrigin.Toast,
                ChangedBy = Actor,
            }, cancellationToken).ConfigureAwait(false);

            if (change.IsFailure)
            {
                result.Conflicts.Add(entry.Id); // changed meanwhile by someone else: nothing to do
            }
            else if (posted is null)
            {
                result.NotPosted.Add(entry.Id);
            }
            else
            {
                result.PostedLate.Add(entry.Id);
            }
        }

        return result;
    }
}
