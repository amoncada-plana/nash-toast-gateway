using Microsoft.Extensions.Options;

namespace Plana.Toast.Gateway.Adapters.NConnect.Auth;

/// <summary>Validates <see cref="NConnectOptions"/> at startup. Messages never include secret values.</summary>
internal sealed class NConnectOptionsValidator : IValidateOptions<NConnectOptions>
{
    public ValidateOptionsResult Validate(string? name, NConnectOptions options)
    {
        var failures = new List<string>();

        if (options.BaseUrl is not { IsAbsoluteUri: true } baseUrl || baseUrl.Scheme != Uri.UriSchemeHttps
            || !baseUrl.AbsolutePath.EndsWith('/'))
        {
            failures.Add($"{nameof(NConnectOptions.BaseUrl)} must be an absolute https URI ending in '/'.");
        }

        if (options.TokenEndpoint is not { IsAbsoluteUri: true } endpoint || endpoint.Scheme != Uri.UriSchemeHttps)
        {
            failures.Add($"{nameof(NConnectOptions.TokenEndpoint)} must be an absolute https URI.");
        }

        Require(options.ClientId, nameof(NConnectOptions.ClientId));
        Require(options.ClientSecret, nameof(NConnectOptions.ClientSecret));
        Require(options.Username, nameof(NConnectOptions.Username));
        Require(options.Password, nameof(NConnectOptions.Password));
        Require(options.Scope, nameof(NConnectOptions.Scope));

        if (options.RenewBeforeExpiry <= TimeSpan.Zero || options.RenewBeforeExpiry >= TimeSpan.FromMinutes(1))
        {
            failures.Add($"{nameof(NConnectOptions.RenewBeforeExpiry)} must be greater than 0 and less than 60 s.");
        }

        if (options.RequestTimeout <= TimeSpan.Zero || options.RequestTimeout > TimeSpan.FromSeconds(5))
        {
            failures.Add($"{nameof(NConnectOptions.RequestTimeout)} must be greater than 0 and at most 5 s.");
        }

        if (options.PostingTimeout <= TimeSpan.Zero || options.PostingTimeout > TimeSpan.FromSeconds(5))
        {
            failures.Add($"{nameof(NConnectOptions.PostingTimeout)} must be greater than 0 and at most 5 s.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);

        void Require(string value, string field)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                failures.Add($"{field} is required.");
            }
        }
    }
}
