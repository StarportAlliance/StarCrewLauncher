using Serilog.Events;

namespace StarportAlliance.StarCrewLauncher.Services;

internal interface ILoggingSettings
{
    bool Enabled { get; set; }

    LogEventLevel Level { get; set; }

    int RetentionDays { get; set; }
}
