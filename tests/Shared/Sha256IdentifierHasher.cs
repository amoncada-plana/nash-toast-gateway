using System.Security.Cryptography;
using System.Text;

using Plana.Toast.Gateway.Application.Ledger;

namespace Plana.Toast.Gateway.Tests.Shared;

/// <summary>Unkeyed identifier hash for tests. Linked into the test projects that need it.</summary>
internal sealed class Sha256IdentifierHasher : IIdentifierHasher
{
    public IdentifierHash Hash(string identifier) => new("t", SHA256.HashData(Encoding.UTF8.GetBytes(identifier)));

    public bool Matches(string identifier, IdentifierHash stored) => Hash(identifier).Value.Span.SequenceEqual(stored.Value.Span);
}
