using Microsoft.Extensions.Options;

namespace Plana.Toast.Gateway.Api.Inbound;

/// <summary>Validates <see cref="ToastInboundOptions"/> at startup. Messages never include key values.</summary>
internal sealed class ToastInboundOptionsValidator : IValidateOptions<ToastInboundOptions>
{
    private const int MinKeyLength = 32;
    private const int MaxKeyLength = 255; // T-02

    public ValidateOptionsResult Validate(string? name, ToastInboundOptions options)
    {
        var failures = new List<string>();

        if (!IsStrongKey(options.InboundApiKey))
        {
            failures.Add(KeyMessage(nameof(ToastInboundOptions.InboundApiKey)));
        }

        if (!string.IsNullOrEmpty(options.InboundApiKeyPrevious) && !IsStrongKey(options.InboundApiKeyPrevious))
        {
            failures.Add(KeyMessage(nameof(ToastInboundOptions.InboundApiKeyPrevious)));
        }

        if (options.RequestDeadline <= TimeSpan.Zero || options.RequestDeadline >= TimeSpan.FromSeconds(5))
        {
            failures.Add($"{ToastInboundOptions.SectionName}:{nameof(ToastInboundOptions.RequestDeadline)} must be greater than 0 and less than 5 s.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);

        static bool IsStrongKey(string key) =>
            key.Length is >= MinKeyLength and <= MaxKeyLength && key.All(c => c is > ' ' and <= '~');

        static string KeyMessage(string field) =>
            $"{ToastInboundOptions.SectionName}:{field} must be {MinKeyLength} to {MaxKeyLength} printable ASCII characters without spaces.";
    }
}
