using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;

using Plana.Toast.Gateway.Adapters.NConnect.Auth;
using Plana.Toast.Gateway.Adapters.NConnect.Players;
using Plana.Toast.Gateway.Adapters.NConnect.Postings;
using Plana.Toast.Gateway.Application.Ports.PlayerSystem;

using Polly;

namespace Plana.Toast.Gateway.Adapters.NConnect;

/// <summary>Registers the nConnect adapter (D-18). Called only by composition roots (Api, Workers).</summary>
public static class NConnectServiceCollectionExtensions
{
    /// <summary>
    /// Registers token renewal, player lookup (key <c>NCONNECT</c>) and the settings refresh. The caller binds the
    /// returned options builder to configuration, e.g. <c>.BindConfiguration(NConnectOptions.SectionName)</c>. Options
    /// are validated at startup.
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

        services.AddHttpClient<NConnectClient>((sp, http) =>
            {
                http.BaseAddress = sp.GetRequiredService<IOptions<NConnectOptions>>().Value.BaseUrl;
                http.Timeout = Timeout.InfiniteTimeSpan; // The resilience handler and the caller's deadline limit it.
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false, // A merged player answers 301: never follow it blindly (UC-01).
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            })
            .RemoveAllLoggers() // The default loggers write the URL, which holds card data and player IDs.
            .AddHttpMessageHandler<NConnectBearerHandler>()
            .AddResilienceHandler("nconnect-reads", static (pipeline, context) => ConfigureReads(
                pipeline, context.ServiceProvider.GetRequiredService<IOptions<NConnectOptions>>().Value.RequestTimeout));

        // Postings: a separate client so the read retry can never re-send a POST (D-46).
        services.AddHttpClient<NConnectPostingClient>((sp, http) =>
            {
                http.BaseAddress = sp.GetRequiredService<IOptions<NConnectOptions>>().Value.BaseUrl;
                http.Timeout = Timeout.InfiniteTimeSpan;
            })
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            })
            .RemoveAllLoggers()
            .AddHttpMessageHandler<NConnectBearerHandler>()
            .AddResilienceHandler("nconnect-postings", static (pipeline, context) => ConfigurePostings(
                pipeline, context.ServiceProvider.GetRequiredService<IOptions<NConnectOptions>>().Value.PostingTimeout));

        services.TryAddSingleton<NConnectSettingsCache>();
        services.AddHostedService<NConnectSettingsRefreshService>();
        services.TryAddKeyedTransient<IPlayerLookup, NConnectPlayerLookup>(NConnectPlayerLookup.SystemKey);
        services.TryAddKeyedTransient<IValuePosting, NConnectValuePosting>(NConnectPlayerLookup.SystemKey);

        return services.AddOptions<NConnectOptions>().ValidateOnStart();
    }

    /// <summary>Reads only (GET): one quick retry, circuit breaker, timeout per attempt.</summary>
    internal static void ConfigureReads(ResiliencePipelineBuilder<HttpResponseMessage> pipeline, TimeSpan attemptTimeout) =>
        pipeline
            .AddRetry(new HttpRetryStrategyOptions
            {
                MaxRetryAttempts = 1,
                Delay = TimeSpan.FromMilliseconds(100),
                UseJitter = true,
            })
            .AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
            {
                FailureRatio = 0.5,
                MinimumThroughput = 10,
                SamplingDuration = TimeSpan.FromSeconds(30),
                BreakDuration = TimeSpan.FromSeconds(5),
            })
            .AddTimeout(attemptTimeout);

    /// <summary>Postings (POST): circuit breaker and timeout, never a retry (D-46).</summary>
    internal static void ConfigurePostings(ResiliencePipelineBuilder<HttpResponseMessage> pipeline, TimeSpan timeout) =>
        pipeline
            .AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
            {
                FailureRatio = 0.5,
                MinimumThroughput = 10,
                SamplingDuration = TimeSpan.FromSeconds(30),
                BreakDuration = TimeSpan.FromSeconds(5),
            })
            .AddTimeout(timeout);
}
