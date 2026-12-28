using Microsoft.Extensions.Logging;

using Plana.Toast.Gateway.Adapters.NConnect.Players;
using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Adapters.NConnect.Postings;

/// <summary>
/// Value posting through nConnect (D-18): idempotent transaction POST (D-05, V-13) and the lookup by
/// ExternalTransactionId (V-14). A posting is never sent twice by the adapter (D-46).
/// </summary>
internal sealed partial class NConnectValuePosting(
    NConnectPostingClient postings, NConnectClient reads, ILogger<NConnectValuePosting> logger) : IValuePosting
{
    /// <summary>nConnect limit of ExternalTransactionId (D-05).</summary>
    internal const int MaxExternalIdLength = 20;

    /// <summary>nConnect limit of Comment (N-12).</summary>
    internal const int MaxCommentLength = 1024;

    public async Task<Result<Posting>> DebitAsync(
        PostingRequest request, PropertySettings property, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(property);
        Check(request.Player, request.AccountKey, request.IdempotencyKey);
        if (string.IsNullOrWhiteSpace(request.Comment) || request.Comment.Length > MaxCommentLength)
        {
            throw new ArgumentException($"The comment is required and at most {MaxCommentLength} characters.", nameof(request));
        }

        var reply = await postings.PostAsync(
            request.Player.PlayerKey,
            new NConnectTransactionRequest
            {
                AccountId = request.AccountKey,
                AccountType = request.Amount.Account == PlayerAccountKind.Points ? property.PointsAccountType : property.CompsAccountType,
                TransactionType = property.DebitTransactionType,
                ExternalTransactionId = request.IdempotencyKey,
                Amount = request.Amount.Units,
                Comment = request.Comment,
            },
            cancellationToken).ConfigureAwait(false);

        return reply.Outcome switch
        {
            NConnectPostingOutcome.Created => Result<Posting>.Success(new Posting(reply.TransactionId!, IsDuplicate: false)),
            NConnectPostingOutcome.Duplicate => Result<Posting>.Success(new Posting(reply.TransactionId!, IsDuplicate: true)),
            NConnectPostingOutcome.Refused => Result<Posting>.Failure(PostingErrors.Refused),
            NConnectPostingOutcome.NotSent => Result<Posting>.Failure(PostingErrors.NotSent),
            _ => Result<Posting>.Failure(PostingErrors.OutcomeUnknown),
        };
    }

    public async Task<Result<PostingLookup>> FindPostingAsync(
        PostingReference reference, PropertySettings property, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(reference);
        Check(reference.Player, reference.AccountKey, reference.IdempotencyKey);

        var found = await reads.FindTransactionsAsync(
            reference.Player.PlayerKey, reference.AccountKey, reference.IdempotencyKey, cancellationToken).ConfigureAwait(false);

        switch (found.Outcome)
        {
            case NConnectOutcome.NotFound:
                return Result<PostingLookup>.Success(PostingLookup.NotPosted);
            case NConnectOutcome.Found:
                var match = found.Value!.FirstOrDefault(t =>
                    string.Equals(t.ExternalTransactionId, reference.IdempotencyKey, StringComparison.Ordinal)
                    && !string.IsNullOrEmpty(t.TransactionId));
                if (match is not null)
                {
                    return Result<PostingLookup>.Success(new PostingLookup(new Posting(match.TransactionId!, IsDuplicate: false)));
                }

                // V-14 answers 404 when nothing matches, so an empty or foreign list is unexpected: stay unknown.
                LogUnexpectedLookup(logger, found.Value!.Length);
                return Result<PostingLookup>.Failure(PlayerErrors.SystemUnavailable);
            default:
                return Result<PostingLookup>.Failure(PlayerErrors.SystemUnavailable);
        }
    }

    private static void Check(PlayerRef player, string accountKey, string idempotencyKey)
    {
        if (player.PlayerSystem != NConnectPlayerLookup.SystemKey)
        {
            throw new ArgumentException("The player belongs to another player system.", nameof(player));
        }

        if (string.IsNullOrEmpty(accountKey))
        {
            throw new ArgumentException("The account is required.", nameof(accountKey));
        }

        if (string.IsNullOrEmpty(idempotencyKey) || idempotencyKey.Length > MaxExternalIdLength)
        {
            throw new ArgumentException($"The idempotency key must have 1 to {MaxExternalIdLength} characters.", nameof(idempotencyKey));
        }
    }

    [LoggerMessage(EventId = 1250, Level = LogLevel.Warning,
        Message = "nConnect posting lookup returned {Count} rows without the requested key; outcome stays unknown.")]
    private static partial void LogUnexpectedLookup(ILogger logger, int count);
}
