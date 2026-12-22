using System.Collections.Frozen;
using System.Security.Cryptography;
using System.Text;

using Microsoft.Extensions.Options;

using Plana.Toast.Gateway.Application.Ledger;

namespace Plana.Toast.Gateway.Infrastructure.Security;

/// <summary>
/// HMAC-SHA256 of a loyalty identifier (D-05), with a key derived from the player-token key ring (D-42) for this purpose
/// only. Rotating the token keys rotates these too; a hash made with a key that was removed no longer matches, and the
/// caller then compares players instead.
/// </summary>
internal sealed class HmacIdentifierHasher : IIdentifierHasher
{
    private static readonly byte[] Purpose = Encoding.UTF8.GetBytes("ledger/identifier-hash");

    private readonly string _currentKeyId;
    private readonly FrozenDictionary<string, byte[]> _keys;

    public HmacIdentifierHasher(IOptions<PlayerTokenOptions> options)
    {
        _currentKeyId = options.Value.CurrentKeyId;
        _keys = options.Value.Keys.ToFrozenDictionary(k => k.Key, k => Derive(k.Value), StringComparer.Ordinal);
    }

    public IdentifierHash Hash(string identifier)
    {
        ArgumentNullException.ThrowIfNull(identifier);
        return new IdentifierHash(_currentKeyId, Compute(_keys[_currentKeyId], identifier));
    }

    public bool Matches(string identifier, IdentifierHash stored)
    {
        ArgumentNullException.ThrowIfNull(identifier);
        ArgumentNullException.ThrowIfNull(stored);

        return _keys.TryGetValue(stored.KeyId, out var key)
            && CryptographicOperations.FixedTimeEquals(Compute(key, identifier), stored.Value.Span);
    }

    private static byte[] Compute(byte[] key, string identifier) => HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(identifier));

    private static byte[] Derive(PlayerTokenKey key) =>
        PlayerTokenOptionsValidator.TryDecode(key.Key, out var master)
            ? HKDF.DeriveKey(HashAlgorithmName.SHA256, master, PlayerTokenOptionsValidator.KeySize, info: Purpose)
            : throw new InvalidOperationException("A player-token key is not valid.");
}
