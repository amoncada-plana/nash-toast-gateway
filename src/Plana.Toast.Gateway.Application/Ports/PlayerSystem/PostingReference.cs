namespace Plana.Toast.Gateway.Application.Ports.PlayerSystem;

/// <summary>What is needed to look a posting up by its idempotency key (D-46). Never reveals the player or the account.</summary>
/// <param name="Player">The player.</param>
/// <param name="AccountKey">The account in the player system. Never log it.</param>
/// <param name="IdempotencyKey">Key the posting was sent with.</param>
public sealed record PostingReference(PlayerRef Player, string AccountKey, string IdempotencyKey)
{
    /// <summary>The reference of a posting request.</summary>
    public static PostingReference For(PostingRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return new PostingReference(request.Player, request.AccountKey, request.IdempotencyKey);
    }

    /// <inheritdoc />
    public override string ToString() => $"{nameof(PostingReference)}({IdempotencyKey})";
}
