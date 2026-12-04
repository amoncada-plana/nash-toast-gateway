using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

using Plana.Toast.Gateway.Adapters.NConnect.Auth;

namespace Plana.Toast.Gateway.Adapters.NConnect;

/// <summary>Registers the nConnect adapter (D-18). Called only by composition roots (Api, Workers).</summary>
public static class NConnectServiceCollectionExtensions
{
    /// <summary>
    /// Registers token renewal and the token cache. The caller binds the returned options builder to configuration,
    /// e.g. <c>.BindConfiguration(NConnectOptions.SectionName)</c>. Options are validated at startup.
    /// </summary>
    public static OptionsBuilder<NConnectOptions> AddNConnectAdapter(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<NConnectOptions>, NConnectOptionsValidator>());
        services.TryAddSingleton<NConnectTokenCache>();
        services.TryAddTransient<NConnectBearerHandler>();

        services.AddHttpClient<NConnectTokenClient>((sp, http) =>
            http.Timeout = sp.GetRequiredService<IOptions<NConnectOptions>>().Value.RequestTimeout);

        services.AddHostedService<NConnectTokenRenewalService>();

        return services.AddOptions<NConnectOptions>().ValidateOnStart();
    }
}
