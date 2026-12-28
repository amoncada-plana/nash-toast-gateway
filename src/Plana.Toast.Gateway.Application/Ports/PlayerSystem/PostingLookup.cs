namespace Plana.Toast.Gateway.Application.Ports.PlayerSystem;

/// <summary>Answer of a posting lookup the player system confirmed: the posting, or that nothing was posted.</summary>
/// <param name="Posting">The posting; null when the player system confirms nothing was posted with the key.</param>
public sealed record PostingLookup(Posting? Posting)
{
    /// <summary>The player system confirms nothing was posted with the key.</summary>
    public static PostingLookup NotPosted { get; } = new((Posting?)null);

    /// <summary>True when the posting exists.</summary>
    public bool WasPosted => Posting is not null;
}
