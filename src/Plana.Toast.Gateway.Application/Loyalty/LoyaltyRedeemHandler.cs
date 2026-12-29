using System.Text.Json;

using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Ledger;
using Plana.Toast.Gateway.Application.Players;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Contracts.Toast.Loyalty;

namespace Plana.Toast.Gateway.Application.Loyalty;

/// <summary>
/// LOYALTY_REDEEM (UC-02, UC-03): one OASIS debit per points or comps redemption on the check (D-38). Inside the per-check
/// lock (D-28): replay check (D-05, D-23) → the player is read again, which re-checks PIN, stops and frozen accounts (D-19)
/// and gives fresh balances (D-36) → the offer rules judge each redemption again, with the limits (D-48, D-49, D-51) →
/// ledger PENDING → the postings, in parallel (D-47) → POSTED or FAILED; an unknown outcome is looked up by its key and, if not
/// found, stays PENDING for the sweeper (D-46) → the answer
/// is saved for a repeat. Always ACCEPT: a redemption that is not posted goes in <c>rejectedRedemptions</c>, so no discount
/// stays on the check without a debit.
/// </summary>
public sealed class LoyaltyRedeemHandler(
    ICheckLock checkLock,
    ToastReplayGuard replayGuard,
    ILedgerStore ledger,
    PlayerIdentification identification,
    ILoyaltyOfferProvider offerProvider,
    IPlayerSystemResolver systems) : ILoyaltyTransactionHandler
{
    /// <summary>Rejection text: the player system could not be reached, or did not answer in time.</summary>
    public const string Unavailable = "Players Club system unavailable. Please try again.";

    /// <summary>Rejection text: the player system answered and refused the debit.</summary>
    public const string Refused = "The Players Club system refused this payment.";

    /// <summary>Ledger <c>created_by</c> / <c>changed_by</c> of the loyalty endpoint.</summary>
    public const string Actor = "API";

    /// <summary>Ledger reason: the player system refused the debit.</summary>
    public const string RefusedReason = "REFUSED";

    /// <summary>Ledger reason: the debit was never sent.</summary>
    public const string NotSentReason = "NOT_SENT";

    // Column sizes of the ledger: a longer value is not a Toast GUID or check number, so it is left out rather than cut.
    private const int MaxGuidLength = 100;
    private const int MaxCheckNumberLength = 50;

    /// <inheritdoc />
    public LoyaltyTransactionType TransactionType => LoyaltyTransactionType.LoyaltyRedeem;

    /// <inheritdoc />
    public async Task<Result<LoyaltyTransactionResponse>> HandleAsync(LoyaltyRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var information = request.Transaction.CheckTransactionInformation;
        var submitted = information?.Redemptions ?? [];

        // Nothing to post, so nothing to record: the answer is the same every time (D-23).
        if (submitted.Count == 0)
        {
            return LoyaltyResponses.Accept();
        }

        if (information!.LoyaltyIdentifier is not { Length: > 0 } identifier)
        {
            return Result<LoyaltyTransactionResponse>.Failure(LoyaltyErrors.InvalidRequest);
        }

        // The lock comes first, so a repeat waits for the first request to finish and then gets its saved answer.
        var lockKey = information.Check?.Guid ?? information.OrderGuid ?? request.TransactionGuid;
        var held = await checkLock.AcquireAsync(lockKey, cancellationToken).ConfigureAwait(false);
        await using (held.ConfigureAwait(false))
        {
            Result<IdentifiedPlayer>? identified = null;
            var decision = await replayGuard.CheckAsync(
                ToReplayRequest(request, information, identifier),
                async ct =>
                {
                    identified = await identification.IdentifyAsync(identifier, request.Property, ct).ConfigureAwait(false);
                    return identified.IsSuccess ? identified.Value.Snapshot.Player : null;
                },
                cancellationToken).ConfigureAwait(false);

            // The same Toast GUID for another player: refused, nothing posted (D-05).
            if (decision.IsFailure)
            {
                return Result<LoyaltyTransactionResponse>.Failure(decision.Error);
            }

            var transaction = decision.Value.Transaction;
            switch (decision.Value.Outcome)
            {
                case ReplayOutcome.Replay:
                    return Result<LoyaltyTransactionResponse>.Success(Saved(transaction));

                case ReplayOutcome.InProgress:
                    // Recorded but never answered, although nobody else holds the lock: the first request stopped. Its debits
                    // stay PENDING for the sweeper (D-27), and the safety net returns one whose discount is gone (D-29).
                    return LoyaltyResponses.Accept(new ResponseCheck { RejectedRedemptions = LoyaltyResponses.RejectAll(submitted, Unavailable) });
            }

            var response = identified is { IsSuccess: true }
                ? await RedeemAsync(request, identified.Value, transaction.Id, information.Check?.DisplayNumber, cancellationToken).ConfigureAwait(false)
                : Answer([], LoyaltyResponses.RejectAll(submitted, Rejection(identified)) ?? []);

            // Saved even when Toast has given up waiting: a repeat must get what was posted, not a second try.
            var body = JsonSerializer.Serialize(response, LoyaltyJsonContext.Default.LoyaltyTransactionResponse);
            await ledger.CompleteTransactionAsync(transaction.Id, 200, body, CancellationToken.None).ConfigureAwait(false);
            return Result<LoyaltyTransactionResponse>.Success(response);
        }
    }

    private async Task<LoyaltyTransactionResponse> RedeemAsync(
        LoyaltyRequest request, IdentifiedPlayer player, long transactionId, string? checkNumber, CancellationToken cancellationToken)
    {
        // Same rules as the offer, on the balances just read: a redemption above what is allowed now posts nothing (D-36, D-51).
        var verdict = await offerProvider.GetOffersAsync(player, request, cancellationToken).ConfigureAwait(false);
        var rejected = new List<RejectedRedemption>(verdict.Rejected ?? []);

        var debits = new List<Debit>();
        foreach (var accepted in verdict.Accepted)
        {
            var debit = await RecordAsync(request, player.Snapshot, accepted, transactionId, checkNumber, cancellationToken).ConfigureAwait(false);
            if (debit is null)
            {
                rejected.Add(Reject(accepted.Redemption, LoyaltyResponses.OfferNotAvailable));
            }
            else
            {
                debits.Add(debit);
            }
        }

        // Different accounts and keys: the debits do not depend on each other (D-47).
        var posting = systems.GetPosting(request.Property.PlayerSystem);
        var results = await Task.WhenAll(debits.Select(d => posting.DebitAsync(d.Request, request.Property, cancellationToken)))
            .ConfigureAwait(false);

        // An unknown outcome is looked up by its key, never sent again (D-46); the lookups also run in parallel.
        var lookups = await Task.WhenAll(debits.Select((d, i) => results[i].IsFailure && results[i].Error == PostingErrors.OutcomeUnknown
                ? LookUpAsync(posting, d, request.Property, cancellationToken)
                : Task.FromResult<Posting?>(null)))
            .ConfigureAwait(false);

        var applied = new List<Redemption>();
        for (var i = 0; i < debits.Count; i++)
        {
            var (debit, result) = (debits[i], results[i]);
            var posted = result.IsSuccess ? result.Value : lookups[i];
            if (posted is not null)
            {
                await ChangeAsync(debit.Entry, LedgerEntryStatus.Posted, reason: null, posted.TransactionId).ConfigureAwait(false);
                applied.Add(debit.Redemption);
            }
            else if (result.Error == PostingErrors.OutcomeUnknown)
            {
                // Not found, or the lookup failed: "not found" right after a timeout may only mean OASIS has not finished.
                // Rejected (no discount without a debit); the entry stays PENDING for the sweeper (D-27, D-46).
                rejected.Add(Reject(debit.Redemption, Unavailable));
            }
            else
            {
                var notSent = result.Error == PostingErrors.NotSent;
                await ChangeAsync(debit.Entry, LedgerEntryStatus.Failed, notSent ? NotSentReason : RefusedReason, null).ConfigureAwait(false);
                rejected.Add(Reject(debit.Redemption, notSent ? Unavailable : Refused));
            }
        }

        return Answer(applied, rejected);
    }

    /// <summary>The debit saved as PENDING before it is sent (D-27); null when it cannot be posted.</summary>
    private async Task<Debit?> RecordAsync(
        LoyaltyRequest request,
        PlayerSnapshot snapshot,
        AcceptedRedemption accepted,
        long transactionId,
        string? checkNumber,
        CancellationToken cancellationToken)
    {
        var isPoints = accepted.Kind == PlayerAccountKind.Points;
        var account = isPoints ? snapshot.Points : snapshot.Comps;
        if (account?.AccountKey is not { } accountKey)
        {
            return null;
        }

        PostingAmount amount;
        Points? points = null;
        int? rate = null;
        if (isPoints)
        {
            if (snapshot.PointsPerDollar is not { } pointsPerDollar || !PointsConversion.IsValidRate(pointsPerDollar))
            {
                return null;
            }

            points = PointsConversion.ToPoints(accepted.Amount, pointsPerDollar);
            rate = pointsPerDollar;
            amount = PostingAmount.Of(points.Value);
        }
        else
        {
            amount = PostingAmount.Of(accepted.Amount);
        }

        var key = PostingIds.NewDebit();
        var entry = await ledger.AddEntryAsync(new NewLedgerEntry
        {
            ToastTransactionId = transactionId,
            PropertyId = request.Property.Id,
            EntryType = LedgerEntryType.Debit,
            ValueKind = isPoints ? LedgerValueKind.Points : LedgerValueKind.Comps,
            Origin = LedgerEntryOrigin.Toast,
            Status = LedgerEntryStatus.Pending,
            Player = snapshot.Player,
            ProviderAccountId = accountKey,
            IdempotencyKey = key,
            OfferIdentifier = accepted.Redemption.Identifier,
            AppliedDiscountGuid = Fit(accepted.Redemption.AppliedDiscountGuid, MaxGuidLength),
            Amount = accepted.Amount,
            Points = points?.Value,
            PointsPerDollar = rate,
            EligibleTotal = accepted.EligibleTotal,
            CreatedBy = Actor,
        }, cancellationToken).ConfigureAwait(false);

        // A key already used: 90 random bits, so practically never. Not posted, rather than posted under another key.
        if (entry.IsFailure)
        {
            return null;
        }

        var posting = new PostingRequest
        {
            Player = snapshot.Player,
            AccountKey = accountKey,
            IdempotencyKey = key,
            Amount = amount,
            Comment = checkNumber is { Length: > 0 } ? $"Toast check {Fit(checkNumber, MaxCheckNumberLength)}" : "Toast check",
        };
        return new Debit(accepted.Redemption, entry.Value, posting);
    }

    /// <summary>
    /// The posting of a debit whose outcome is unknown, or null when it was not found, the lookup failed, or the request ran
    /// out of time: then the answer to Toast is still given and saved.
    /// </summary>
    private static async Task<Posting?> LookUpAsync(
        IValuePosting posting, Debit debit, PropertySettings property, CancellationToken cancellationToken)
    {
        try
        {
            var found = await posting.FindPostingAsync(PostingReference.For(debit.Request), property, cancellationToken).ConfigureAwait(false);
            return found.IsSuccess ? found.Value.Posting : null;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    /// <summary>Records what the player system answered. Not cancelled: a debit that was posted must be recorded as posted.</summary>
    private async Task ChangeAsync(LedgerEntry entry, LedgerEntryStatus status, string? reason, string? providerTransactionId)
    {
        var changed = await ledger.ChangeStatusAsync(new LedgerStatusChange
        {
            EntryId = entry.Id,
            ExpectedStatus = LedgerEntryStatus.Pending,
            NewStatus = status,
            Reason = reason,
            ProviderTransactionId = providerTransactionId,
            ChangedBy = Actor,
        }, CancellationToken.None).ConfigureAwait(false);

        // Only this request moves its own PENDING entries while it holds the check lock.
        if (changed.IsFailure)
        {
            throw new InvalidOperationException($"Ledger entry {entry.Id} could not change to {status}: {changed.Error.Code}.");
        }
    }

    private static string Rejection(Result<IdentifiedPlayer>? identified) =>
        identified is null || identified.Error == PlayerErrors.SystemUnavailable ? Unavailable : LoyaltyResponses.OfferNotAvailable;

    private static LoyaltyTransactionResponse Answer(IReadOnlyList<Redemption> applied, IReadOnlyList<RejectedRedemption> rejected) => new()
    {
        TransactionStatus = LoyaltyTransactionStatus.Accept,
        CheckResponse = new ResponseCheck
        {
            AppliedRedemptions = applied.Count > 0 ? applied : null,
            RejectedRedemptions = rejected.Count > 0 ? rejected : null,
        },
    };

    private static LoyaltyTransactionResponse Saved(ToastTransactionRecord transaction) =>
        transaction.ResponseBody is { } body
        && JsonSerializer.Deserialize(body, LoyaltyJsonContext.Default.LoyaltyTransactionResponse) is { } response
            ? response
            : throw new InvalidOperationException($"Toast transaction {transaction.Id} is completed without a saved answer.");

    private static ToastReplayRequest ToReplayRequest(LoyaltyRequest request, TransactionInformationCheck information, string identifier) => new()
    {
        TransactionGuid = request.TransactionGuid,
        TransactionType = LoyaltyTransactionType.LoyaltyRedeem,
        PropertyId = request.Property.Id,
        RestaurantExternalId = request.RestaurantExternalId,
        Identifier = identifier,
        OrderGuid = Fit(information.OrderGuid, MaxGuidLength),
        CheckGuid = Fit(information.Check?.Guid, MaxGuidLength),
        CheckNumber = Fit(information.Check?.DisplayNumber, MaxCheckNumberLength),
    };

    private static RejectedRedemption Reject(Redemption redemption, string message) => new() { Redemption = redemption, Message = message };

    private static string? Fit(string? value, int maxLength) => value is { Length: > 0 } && value.Length <= maxLength ? value : null;

    private sealed record Debit(Redemption Redemption, LedgerEntry Entry, PostingRequest Request);
}
