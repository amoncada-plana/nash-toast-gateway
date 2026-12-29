using Microsoft.Extensions.Options;

namespace Plana.Toast.Gateway.Infrastructure.Toast;

/// <summary>Validates <see cref="ToastApiOptions"/> at startup. Messages never include secret values.</summary>
internal sealed class ToastApiOptionsValidator : IValidateOptions<ToastApiOptions>
{
    public ValidateOptionsResult Validate(string? name, ToastApiOptions options)
    {
        var failures = new List<string>();

        if (options.BaseUrl is not { IsAbsoluteUri: true } baseUrl || baseUrl.Scheme != Uri.UriSchemeHttps
            || !baseUrl.AbsolutePath.EndsWith('/'))
        {
            failures.Add($"Toast:{nameof(ToastApiOptions.BaseUrl)} must be an absolute https URI ending in '/'.");
        }

        if (string.IsNullOrWhiteSpace(options.ClientId))
        {
            failures.Add($"Toast:{nameof(ToastApiOptions.ClientId)} is required.");
        }

        if (string.IsNullOrWhiteSpace(options.ClientSecret))
        {
            failures.Add($"Toast:{nameof(ToastApiOptions.ClientSecret)} is required.");
        }

        if (options.RequestTimeout <= TimeSpan.Zero || options.RequestTimeout > TimeSpan.FromMinutes(2))
        {
            failures.Add($"Toast:{nameof(ToastApiOptions.RequestTimeout)} must be greater than 0 and at most 2 minutes.");
        }

        if (options.RenewBeforeExpiry <= TimeSpan.Zero || options.RenewBeforeExpiry > TimeSpan.FromHours(1))
        {
            failures.Add($"Toast:{nameof(ToastApiOptions.RenewBeforeExpiry)} must be greater than 0 and at most 1 hour.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
