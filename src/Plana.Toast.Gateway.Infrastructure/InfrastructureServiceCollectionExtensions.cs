using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

using Plana.Toast.Gateway.Application.Configuration;
using Plana.Toast.Gateway.Application.Ledger;
using Plana.Toast.Gateway.Application.Players;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;
using Plana.Toast.Gateway.Infrastructure.Configuration;
using Plana.Toast.Gateway.Infrastructure.Persistence;
using Plana.Toast.Gateway.Infrastructure.PlayerSystem;
using Plana.Toast.Gateway.Infrastructure.Security;

namespace Plana.Toast.Gateway.Infrastructure;

/// <summary>Registers infrastructure services. The caller binds each returned options builder to configuration.</summary>
public static class InfrastructureServiceCollectionExtensions
{
    /// <summary>Per-property settings from configuration (D-40) and the adapter resolver. Bind to the configuration root.</summary>
    public static OptionsBuilder<PropertiesOptions> AddPropertySettings(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<PropertiesOptions>, PropertiesOptionsValidator>());
        services.TryAddSingleton<IPropertySettingsProvider, ConfigurationPropertySettingsProvider>();
        services.TryAddScoped<IPlayerSystemResolver, KeyedPlayerSystemResolver>();
        return services.AddOptions<PropertiesOptions>().ValidateOnStart();
    }

    /// <summary>Opaque player tokens (D-42). Bind to <see cref="PlayerTokenOptions.SectionName"/>.</summary>
    public static OptionsBuilder<PlayerTokenOptions> AddPlayerTokens(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<PlayerTokenOptions>, PlayerTokenOptionsValidator>());
        services.TryAddSingleton<IPlayerTokenService, AesGcmPlayerTokenService>();
        return services.AddOptions<PlayerTokenOptions>().ValidateOnStart();
    }

    /// <summary>
    /// The ledger in PostgreSQL (D-43) and the identifier hasher (D-05). Reads the connection string from
    /// <see cref="GatewayDatabaseOptions.ConnectionStringKey"/>; the hasher needs <see cref="AddPlayerTokens"/>.
    /// </summary>
    public static IServiceCollection AddGatewayDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.TryAddSingleton(TimeProvider.System);
        services.AddOptions<GatewayDatabaseOptions>()
            .Configure(o => o.ConnectionString = configuration[GatewayDatabaseOptions.ConnectionStringKey] ?? string.Empty)
            .Validate(o => !string.IsNullOrWhiteSpace(o.ConnectionString), $"'{GatewayDatabaseOptions.ConnectionStringKey}' is not configured.")
            .ValidateOnStart();
        services.AddDbContext<GatewayDbContext>((sp, options) =>
            options.UseNpgsql(sp.GetRequiredService<IOptions<GatewayDatabaseOptions>>().Value.ConnectionString));
        services.TryAddScoped<ILedgerStore, EfLedgerStore>();
        services.TryAddSingleton<IIdentifierHasher, HmacIdentifierHasher>();
        return services;
    }
}
