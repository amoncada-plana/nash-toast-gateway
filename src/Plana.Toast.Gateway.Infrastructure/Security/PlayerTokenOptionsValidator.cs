using Microsoft.Extensions.Options;

namespace Plana.Toast.Gateway.Infrastructure.Security;

/// <summary>Validates the key ring at startup. Messages never include key material.</summary>
internal sealed class PlayerTokenOptionsValidator : IValidateOptions<PlayerTokenOptions>
{
    internal const int KeySize = 32;

    public ValidateOptionsResult Validate(string? name, PlayerTokenOptions options)
    {
        var failures = new List<string>();

        if (!options.Keys.ContainsKey(options.CurrentKeyId))
        {
            failures.Add($"{PlayerTokenOptions.SectionName}:{nameof(PlayerTokenOptions.CurrentKeyId)} must name one of the configured keys.");
        }

        foreach (var (id, key) in options.Keys)
        {
            if (id.Length is 0 or > 8 || !id.All(char.IsAsciiLetterOrDigit))
            {
                failures.Add($"{PlayerTokenOptions.SectionName}: key id '{id}' must be 1 to 8 letters or digits.");
            }

            if (!TryDecode(key.Key, out _))
            {
                failures.Add($"{PlayerTokenOptions.SectionName}: key '{id}' must be {KeySize} bytes in Base64.");
            }

            if (id != options.CurrentKeyId && key.AcceptUntil is null)
            {
                failures.Add($"{PlayerTokenOptions.SectionName}: replaced key '{id}' needs {nameof(PlayerTokenKey.AcceptUntil)}.");
            }
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    internal static bool TryDecode(string base64, out byte[] key)
    {
        key = new byte[KeySize];
        var buffer = new byte[Math.Max(KeySize, base64.Length)];
        if (!Convert.TryFromBase64String(base64, buffer, out var written) || written != KeySize)
        {
            return false;
        }

        buffer.AsSpan(0, KeySize).CopyTo(key);
        return true;
    }
}
