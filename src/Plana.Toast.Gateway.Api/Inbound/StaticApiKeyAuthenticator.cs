using System.Security.Cryptography;
using System.Text;

using Microsoft.Extensions.Options;

using Plana.Toast.Gateway.Contracts.Toast;

namespace Plana.Toast.Gateway.Api.Inbound;

/// <summary>Compares the bare <c>Authorization</c> value with the configured keys in constant time (T-02, D-34).</summary>
internal sealed class StaticApiKeyAuthenticator : IInboundAuthenticator
{
    private readonly byte[][] _keyHashes;

    public StaticApiKeyAuthenticator(IOptions<ToastInboundOptions> options)
    {
        string?[] keys = [options.Value.InboundApiKey, options.Value.InboundApiKeyPrevious];
        _keyHashes = [.. keys.Where(k => !string.IsNullOrEmpty(k)).Select(k => Hash(k!))];
    }

    public bool IsAuthenticated(HttpRequest request)
    {
        if (request.Headers[ToastHeaders.Authorization] is not [{ Length: > 0 } presented])
        {
            return false;
        }

        var hash = Hash(presented);
        var matches = false;
        foreach (var key in _keyHashes)
        {
            matches |= CryptographicOperations.FixedTimeEquals(hash, key);
        }

        return matches;
    }

    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}
