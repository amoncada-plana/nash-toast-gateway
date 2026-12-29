namespace Plana.Toast.Gateway.Application.Ports.PlayerSystem;

/// <summary>A debit to post. <see cref="ToString"/> never reveals the player or the account.</summary>
public sealed record PostingRequest
{
    /// <summary>The player.</summary>
    public required PlayerRef Player { get; init; }

    /// <summary>The account in the player system (<see cref="PlayerAccountBalance.AccountKey"/>). Never log it.</summary>
    public required string AccountKey { get; init; }

    /// <summary>Gateway key that makes the posting idempotent (Ledger.PostingIds, at most 20 characters, D-05).</summary>
    public required string IdempotencyKey { get; init; }

    /// <summary>Amount and account kind.</summary>
    public required PostingAmount Amount { get; init; }

    /// <summary>Audit text, e.g. the Toast check number (D-10). No player data.</summary>
    public required string Comment { get; init; }

    /// <inheritdoc />
    public override string ToString() => $"{nameof(PostingRequest)}({Amount.Account}, {IdempotencyKey})";
}
