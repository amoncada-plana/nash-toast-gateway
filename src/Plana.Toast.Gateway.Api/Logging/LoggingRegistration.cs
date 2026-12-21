using System.Globalization;

using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace Plana.Toast.Gateway.Api.Logging;

/// <summary>Serilog: console, rolling JSON files and, on servers, warnings in the Windows Event Log.</summary>
internal static class LoggingRegistration
{
    /// <summary>Configuration key of the rolling log file path, e.g. <c>D:\PlanaGateway\logs\api-.log</c>.</summary>
    public const string FilePathKey = "LogFile:Path";

    // The source must be created once per server by an administrator (docs/secrets-runbook.md §4).
    private const string EventSource = "Plana Toast Gateway";

    /// <summary>Configures logging. Levels come from the <c>Serilog</c> section.</summary>
    public static void AddGatewayLogging(this WebApplicationBuilder builder) =>
        builder.Services.AddSerilog(logging =>
        {
            logging
                .ReadFrom.Configuration(builder.Configuration)
                .Enrich.FromLogContext()
                .Destructure.With<SensitiveDataPolicy>()
                .WriteTo.Console(formatProvider: CultureInfo.InvariantCulture);

            if (builder.Configuration[FilePathKey] is { Length: > 0 } path)
            {
                logging.WriteTo.File(new CompactJsonFormatter(), path, rollingInterval: RollingInterval.Day);
            }

            if (OperatingSystem.IsWindows() && !builder.Environment.IsDevelopment())
            {
                logging.WriteTo.EventLog(EventSource, manageEventSource: false, restrictedToMinimumLevel: LogEventLevel.Warning,
                    formatProvider: CultureInfo.InvariantCulture);
            }
        });
}
