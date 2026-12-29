using Microsoft.Extensions.DependencyInjection.Extensions;

using Plana.Toast.Gateway.Application.Menus;
using Plana.Toast.Gateway.Infrastructure;
using Plana.Toast.Gateway.Infrastructure.Toast;

namespace Plana.Toast.Gateway.Workers.Menus;

/// <summary>Registers the menu sync job (P1.5.2).</summary>
internal static class MenuSyncRegistration
{
    /// <summary>
    /// Registers the job. The Toast API client is registered (and its options validated) only when the job is enabled, so
    /// the host starts without Toast credentials until they arrive (P1.5.1).
    /// </summary>
    public static IServiceCollection AddMenuSync(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<MenuSyncOptions>()
            .BindConfiguration(MenuSyncOptions.SectionName)
            .Validate(o => o.Interval >= TimeSpan.FromMinutes(1) && o.Interval <= TimeSpan.FromHours(24),
                $"{MenuSyncOptions.SectionName}:{nameof(MenuSyncOptions.Interval)} must be between 1 minute and 24 hours.")
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<MenuSync>();
        services.AddHostedService<MenuSyncService>();

        if (configuration.GetValue<bool>($"{MenuSyncOptions.SectionName}:{nameof(MenuSyncOptions.Enabled)}"))
        {
            services.AddToastApi().BindConfiguration(ToastApiOptions.SectionName);
        }

        return services;
    }
}
