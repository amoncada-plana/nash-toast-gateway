namespace Plana.Toast.Gateway.Application.Ledger;

/// <summary>Makes and checks keyed hashes of loyalty identifiers (D-05).</summary>
public interface IIdentifierHasher
{
    /// <summary>Hash with the current key.</summary>
    IdentifierHash Hash(string identifier);

    /// <summary>True when <paramref name="identifier"/> gives <paramref name="stored"/>; false when that key is no longer known.</summary>
    bool Matches(string identifier, IdentifierHash stored);
}
