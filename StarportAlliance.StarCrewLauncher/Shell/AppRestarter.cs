using Microsoft.Extensions.Logging;
using Microsoft.Windows.AppLifecycle;
using Serilog.Events;
using StarportAlliance.StarCrewLauncher.Shared.Settings;
using StarportAlliance.StarCrewLauncher.Shared.Theme;
using Windows.ApplicationModel.Core;

namespace StarportAlliance.StarCrewLauncher.Shell;

internal sealed class AppRestarter
{
    private readonly ILogger<AppRestarter> _logger;
    private readonly LoggingSettings _loggingSettings;
    private readonly ThemeSettings _themeSettings;
    private RestartSnapshot? _baseline;

    public AppRestarter(
        ILogger<AppRestarter> logger,
        LoggingSettings loggingSettings,
        ThemeSettings themeSettings
    )
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(loggingSettings);
        ArgumentNullException.ThrowIfNull(themeSettings);
        _logger = logger;
        _loggingSettings = loggingSettings;
        _themeSettings = themeSettings;
    }

    public event EventHandler? RestartRequiredChanged;

    public bool IsRestartRequired { get; private set; }

    public void RefreshRestartRequired()
    {
        RestartSnapshot current = Capture();
        bool required = _baseline is { } baseline && current != baseline;
        _baseline ??= current;
        if (required == IsRestartRequired)
        {
            return;
        }

        IsRestartRequired = required;
        RestartRequiredChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Restart()
    {
        _logger.LogInformation("重启应用以应用设置");
        AppRestartFailureReason reason = AppInstance.Restart(string.Empty);
        if (reason != AppRestartFailureReason.RestartPending)
        {
            _logger.LogWarning("重启应用失败：{Reason}", reason);
        }
    }

    private RestartSnapshot Capture()
    {
        BackgroundKind background = _themeSettings.Background;
        bool solid = background == BackgroundKind.SolidColor;
        bool image = background == BackgroundKind.Image;
        bool followsTheme = solid && _themeSettings.SolidBackgroundFollowsTheme;
        bool customImage = image && _themeSettings.UseCustomBackgroundImage;
        return new(
            _loggingSettings.Enabled,
            _loggingSettings.Level,
            _loggingSettings.RetentionDays,
            background,
            solid && !followsTheme ? _themeSettings.SolidBackgroundColor : null,
            followsTheme,
            customImage ? _themeSettings.BackgroundImagePath : null,
            image && !customImage ? _themeSettings.BuiltInBackgroundId : null,
            customImage
        );
    }

    private readonly record struct RestartSnapshot(
        bool LoggingEnabled,
        LogEventLevel LogLevel,
        int RetentionDays,
        BackgroundKind Background,
        string? SolidBackgroundColor,
        bool SolidBackgroundFollowsTheme,
        string? BackgroundImagePath,
        string? BuiltInBackgroundId,
        bool UseCustomBackgroundImage
    );
}
