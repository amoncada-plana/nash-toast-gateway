using Plana.Toast.Gateway.Infrastructure.Configuration;

var builder = WebApplication.CreateBuilder(args);

// D-35: DEV reads secrets from user-secrets (added by the default builder); servers read the DPAPI file.
if (!builder.Environment.IsDevelopment())
{
    if (!OperatingSystem.IsWindows())
    {
        throw new PlatformNotSupportedException("The DPAPI secrets file requires Windows.");
    }

    var secretsPath = builder.Configuration[DpapiSecretsFile.PathConfigurationKey]
        ?? throw new InvalidOperationException($"'{DpapiSecretsFile.PathConfigurationKey}' is not configured.");
    builder.Configuration.AddInMemoryCollection(DpapiSecretsFile.Read(secretsPath));
}

builder.Services.AddHealthChecks();

var app = builder.Build();

app.MapHealthChecks("/health");

await app.RunAsync().ConfigureAwait(false);
