using Microsoft.Extensions.DependencyInjection.Extensions;

using Plana.Toast.Gateway.Application.Ledger;

namespace Plana.Toast.Gateway.Workers.Postings;

/// <summary>Registers the PENDING sweeper (P1.8.4). Needs the database, property settings and player-system adapters.</summary>
internal static class PendingSweepRegistration
{
    public static IServiceCollection AddPendingSweep(this IServiceCollection services)
    {
        services.AddOptions<PendingSweepOptions>()
            .BindConfiguration(PendingSweepOptions.SectionName)
            .Validate(o => o.Interval >= TimeSpan.FromSeconds(10) && o.Interval <= TimeSpan.FromHours(1),
                $"{PendingSweepOptions.SectionName}:{nameof(PendingSweepOptions.Interval)} must be between 10 seconds and 1 hour.")
            .Validate(o => o.GracePeriod >= TimeSpan.FromSeconds(30) && o.GracePeriod <= TimeSpan.FromHours(1),
                $"{PendingSweepOptions.SectionName}:{nameof(PendingSweepOptions.GracePeriod)} must be between 30 seconds and 1 hour.")
            .Validate(o => o.BatchSize is >= 1 and <= 500,
                $"{PendingSweepOptions.SectionName}:{nameof(PendingSweepOptions.BatchSize)} must be between 1 and 500.")
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<PendingPostingSweeper>();
        services.AddHostedService<PendingSweepService>();
        return services;
    }
}
