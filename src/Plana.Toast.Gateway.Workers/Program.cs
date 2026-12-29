using Plana.Toast.Gateway.Adapters.NConnect;
using Plana.Toast.Gateway.Adapters.NConnect.Auth;
using Plana.Toast.Gateway.Infrastructure;
using Plana.Toast.Gateway.Infrastructure.Configuration;
using Plana.Toast.Gateway.Workers.Menus;
using Plana.Toast.Gateway.Workers.Postings;

var builder = Host.CreateApplicationBuilder(args);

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

// The property settings check that each property's player system has an adapter, so the adapter is registered here too.
builder.Services.AddNConnectAdapter().BindConfiguration(NConnectOptions.SectionName);
builder.Services.AddPropertySettings().Bind(builder.Configuration);
builder.Services.AddGatewayDatabase(builder.Configuration);
builder.Services.AddMenuSync(builder.Configuration);
builder.Services.AddPendingSweep();

var host = builder.Build();

await host.RunAsync().ConfigureAwait(false);
