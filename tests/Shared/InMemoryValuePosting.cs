using Plana.Toast.Gateway.Application.Common;
using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Tests.Shared;

/// <summary>In-memory posting port that behaves like an idempotent player system (D-18 §11). Linked into test projects.</summary>
internal sealed class InMemoryValuePosting : IValuePosting
{
    private readonly Dictionary<(PlayerRef Player, string Account, string Key), (string TransactionId, PostingAmount Amount)> _posted = [];
    private readonly List<PostingRequest> _sent = [];
    private int _nextTransactionId = 278_700;

    /// <summary>Debits are not sent; lookups fail.</summary>
    public bool IsDown { get; set; }

    /// <summary>Debits are refused; nothing is posted.</summary>
    public bool Refuses { get; set; }

    /// <summary>Debits are posted but the answer is lost (timeout after posting).</summary>
    public bool LosesAnswers { get; set; }

    /// <summary>Debits time out before posting.</summary>
    public bool TimesOutBeforePosting { get; set; }

    /// <summary>Lookups fail even when the system is up.</summary>
    public bool LookupFails { get; set; }

    /// <summary>Every debit sent, in order.</summary>
    public IReadOnlyList<PostingRequest> Sent
    {
        get
        {
            lock (_posted)
            {
                return [.. _sent];
            }
        }
    }

    /// <summary>Postings made, at most one per key.</summary>
    public int PostedCount
    {
        get
        {
            lock (_posted)
            {
                return _posted.Count;
            }
        }
    }

    public Task<Result<Posting>> DebitAsync(PostingRequest request, PropertySettings property, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_posted)
        {
            if (IsDown)
            {
                return Task.FromResult(Result<Posting>.Failure(PostingErrors.NotSent));
            }

            _sent.Add(request);
            if (Refuses)
            {
                return Task.FromResult(Result<Posting>.Failure(PostingErrors.Refused));
            }

            if (TimesOutBeforePosting)
            {
                return Task.FromResult(Result<Posting>.Failure(PostingErrors.OutcomeUnknown));
            }

            var key = (request.Player, request.AccountKey, request.IdempotencyKey);
            var duplicate = _posted.TryGetValue(key, out var earlier);
            if (!duplicate)
            {
                earlier = ((_nextTransactionId++).ToString(System.Globalization.CultureInfo.InvariantCulture), request.Amount);
                _posted[key] = earlier;
            }

            return Task.FromResult(LosesAnswers
                ? Result<Posting>.Failure(PostingErrors.OutcomeUnknown)
                : Result<Posting>.Success(new Posting(earlier.TransactionId, duplicate)));
        }
    }

    public Task<Result<PostingLookup>> FindPostingAsync(PostingReference reference, PropertySettings property, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(reference);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_posted)
        {
            if (IsDown || LookupFails)
            {
                return Task.FromResult(Result<PostingLookup>.Failure(PlayerErrors.SystemUnavailable));
            }

            return Task.FromResult(Result<PostingLookup>.Success(
                _posted.TryGetValue((reference.Player, reference.AccountKey, reference.IdempotencyKey), out var found)
                    ? new PostingLookup(new Posting(found.TransactionId, IsDuplicate: false))
                    : PostingLookup.NotPosted));
        }
    }
}
