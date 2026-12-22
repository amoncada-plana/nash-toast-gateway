namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>Keyed hash of a loyalty identifier (D-05). The identifier itself is never stored: it can be card data.</summary>
/// <param name="KeyId">Key that made the hash, so it can still be checked after a key rotation.</param>
/// <param name="Value">The hash.</param>
public sealed record IdentifierHash(string KeyId, ReadOnlyMemory<byte> Value)
{
    /// <summary>Equal when the key and the bytes are equal (a record would compare the memory by reference).</summary>
    public bool Equals(IdentifierHash? other) =>
        other is not null && KeyId == other.KeyId && Value.Span.SequenceEqual(other.Value.Span);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(KeyId);
        hash.AddBytes(Value.Span);
        return hash.ToHashCode();
    }

    /// <inheritdoc />
    public override string ToString() => $"{nameof(IdentifierHash)}({KeyId})";
}
