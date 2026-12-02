using System.Globalization;
using Serilog;
using StarportAlliance.StarCrewLauncher.Shared.Settings;

namespace StarportAlliance.StarCrewLauncher.Shared.Services;

internal static class LoggingBootstrap
{
    public static void Configure(LoggingSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Directory.CreateDirectory(AppPaths.LogDirectory);

        LoggerConfiguration config = new();
        if (settings.Enabled)
        {
            config = config
                .MinimumLevel.Is(settings.Level)
                .WriteTo.File(
                    Path.Combine(AppPaths.LogDirectory, "scl-.log"),
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: settings.RetentionDays,
                    formatProvider: CultureInfo.InvariantCulture,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {SourceContext} {Message:lj}{NewLine}{Exception}"
                );
        }

        Log.Logger = config.CreateLogger();
    }
}
