using System.Buffers.Text;
using System.Collections.Frozen;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

using Microsoft.Extensions.Options;

using Plana.Toast.Gateway.Application.Players;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

namespace Plana.Toast.Gateway.Infrastructure.Security;

/// <summary>
/// Opaque player token (D-42): <c>pt.&lt;keyId&gt;.&lt;base64url(nonce | tag | ciphertext)&gt;</c>, AES-256-GCM.
/// </summary>
/// <remarks>
/// The nonce is an HMAC of the content under a separate derived key, so the same player and lookup method always give
/// the same token. A nonce repeats only for identical content, which gives identical output, so GCM stays safe.
/// </remarks>
internal sealed class AesGcmPlayerTokenService : IPlayerTokenService
{
    private const string Prefix = "pt.";
    private const char FieldSeparator = '\n';
    private const int MaxTokenLength = 512;

    private static readonly int NonceSize = AesGcm.NonceByteSizes.MaxSize;
    private static readonly int TagSize = AesGcm.TagByteSizes.MaxSize;

    private readonly TimeProvider _timeProvider;
    private readonly string _currentKeyId;
    private readonly FrozenDictionary<string, DerivedKeys> _keys;

    public AesGcmPlayerTokenService(IOptions<PlayerTokenOptions> options, TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
        _currentKeyId = options.Value.CurrentKeyId;
        _keys = options.Value.Keys.ToFrozenDictionary(k => k.Key, k => DerivedKeys.From(k.Value), StringComparer.Ordinal);
    }

    public bool IsToken(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value.StartsWith(Prefix, StringComparison.Ordinal);
    }

    public string Protect(PlayerToken token)
    {
        ArgumentNullException.ThrowIfNull(token);

        // The player key goes last, so it is the only field that could contain the separator.
        var content = Encoding.UTF8.GetBytes(string.Join(
            FieldSeparator,
            ((int)token.Method).ToString(CultureInfo.InvariantCulture), token.PropertyId, token.Player.PlayerSystem, token.Player.PlayerKey));

        var keys = _keys[_currentKeyId];
        var header = Prefix + _currentKeyId;
        var output = new byte[NonceSize + TagSize + content.Length];
        var nonce = output.AsSpan(0, NonceSize);
        HMACSHA256.HashData(keys.Nonce, content).AsSpan(0, NonceSize).CopyTo(nonce);

        using var aes = new AesGcm(keys.Encryption, TagSize);
        aes.Encrypt(nonce, content, output.AsSpan(NonceSize + TagSize), output.AsSpan(NonceSize, TagSize), Encoding.UTF8.GetBytes(header));

        return $"{header}.{Base64Url.EncodeToString(output)}";
    }

    public PlayerToken? Unprotect(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (value.Length > MaxTokenLength || value.Split('.') is not ["pt", var keyId, var payload]
            || !_keys.TryGetValue(keyId, out var keys)
            || (keyId != _currentKeyId && !(keys.AcceptUntil > _timeProvider.GetUtcNow())))
        {
            return null;
        }

        try
        {
            var input = Base64Url.DecodeFromChars(payload);
            if (input.Length <= NonceSize + TagSize)
            {
                return null;
            }

            var content = new byte[input.Length - NonceSize - TagSize];
            using var aes = new AesGcm(keys.Encryption, TagSize);
            aes.Decrypt(input.AsSpan(0, NonceSize), input.AsSpan(NonceSize + TagSize), input.AsSpan(NonceSize, TagSize), content,
                Encoding.UTF8.GetBytes(Prefix + keyId));

            return Encoding.UTF8.GetString(content).Split(FieldSeparator, 4) is [var method, var propertyId, var system, var playerKey]
                && Enum.TryParse<PlayerLookupMethod>(method, out var lookupMethod) && Enum.IsDefined(lookupMethod)
                    ? new PlayerToken(propertyId, new PlayerRef(system, playerKey), lookupMethod)
                    : null;
        }
        catch (Exception ex) when (ex is FormatException or CryptographicException)
        {
            return null;
        }
    }

    private sealed record DerivedKeys(byte[] Encryption, byte[] Nonce, DateTimeOffset? AcceptUntil)
    {
        public static DerivedKeys From(PlayerTokenKey key)
        {
            if (!PlayerTokenOptionsValidator.TryDecode(key.Key, out var master))
            {
                throw new InvalidOperationException("A player-token key is not valid.");
            }

            return new DerivedKeys(Derive(master, "player-token/encryption"), Derive(master, "player-token/nonce"), key.AcceptUntil);
        }

        private static byte[] Derive(byte[] master, string purpose) =>
            HKDF.DeriveKey(HashAlgorithmName.SHA256, master, PlayerTokenOptionsValidator.KeySize, info: Encoding.UTF8.GetBytes(purpose));
    }
}
