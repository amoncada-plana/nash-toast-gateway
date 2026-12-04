using System.Globalization;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Plana.Toast.Gateway.Infrastructure.Configuration;

/// <summary>
/// Reads the server-side secrets file (D-35): a JSON object encrypted with machine-scope DPAPI and an app-specific
/// entropy, readable only by the identities granted on its folder (deploy/Set-SecretsAcl.ps1). The file is written by
/// deploy/Set-GatewaySecret.ps1 on the server and never leaves it. Keys use configuration syntax
/// (e.g. <c>NConnect:ClientSecret</c>); nested objects are also accepted. Exception messages never contain file content.
/// </summary>
[SupportedOSPlatform("windows")]
public static class DpapiSecretsFile
{
    /// <summary>Configuration key that holds the absolute path of the secrets file.</summary>
    public const string PathConfigurationKey = "Secrets:FilePath";

    // Not a secret: it only separates this file's DPAPI purpose from others on the machine.
    // Must match $entropy in deploy/Set-GatewaySecret.ps1.
    private static readonly byte[] Entropy = Encoding.UTF8.GetBytes("Plana.Toast.Gateway.Secrets.v1");

    /// <summary>Encrypts a UTF-8 JSON payload in the secrets-file format (used by tests and tooling).</summary>
    public static byte[] Protect(byte[] utf8Json)
    {
        ArgumentNullException.ThrowIfNull(utf8Json);
        return ProtectedData.Protect(utf8Json, Entropy, DataProtectionScope.LocalMachine);
    }

    /// <summary>Decrypts the file and flattens it to configuration key/value pairs.</summary>
    /// <exception cref="FileNotFoundException">The file does not exist.</exception>
    /// <exception cref="InvalidOperationException">The file cannot be decrypted on this machine or is not a JSON object.</exception>
    public static IReadOnlyDictionary<string, string?> Read(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Secrets file not found. Provision it with deploy/Set-GatewaySecret.ps1.", path);
        }

        byte[] plain;
        try
        {
            plain = ProtectedData.Unprotect(File.ReadAllBytes(path), Entropy, DataProtectionScope.LocalMachine);
        }
        catch (CryptographicException ex)
        {
            throw new InvalidOperationException(
                $"Secrets file '{path}' could not be decrypted on this machine. Re-provision it on this server with deploy/Set-GatewaySecret.ps1.",
                ex);
        }

        try
        {
            return Parse(plain);
        }
        catch (JsonException)
        {
            // The inner exception is dropped on purpose: parser messages can quote file content.
            throw new InvalidOperationException($"Secrets file '{path}' does not contain a valid JSON object.");
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
        }
    }

    private static Dictionary<string, string?> Parse(byte[] utf8Json)
    {
        using var document = JsonDocument.Parse(utf8Json);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException();
        }

        var data = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        Flatten(document.RootElement, prefix: null, data);
        return data;
    }

    private static void Flatten(JsonElement element, string? prefix, Dictionary<string, string?> data)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                foreach (var property in element.EnumerateObject())
                {
                    Flatten(property.Value, Combine(prefix, property.Name), data);
                }

                break;

            case JsonValueKind.Array:
                var index = 0;
                foreach (var item in element.EnumerateArray())
                {
                    Flatten(item, Combine(prefix, index.ToString(CultureInfo.InvariantCulture)), data);
                    index++;
                }

                break;

            case JsonValueKind.String:
                data[prefix!] = element.GetString();
                break;

            case JsonValueKind.Null:
                data[prefix!] = null;
                break;

            default:
                data[prefix!] = element.GetRawText();
                break;
        }
    }

    private static string Combine(string? prefix, string key) => prefix is null ? key : $"{prefix}:{key}";
}
