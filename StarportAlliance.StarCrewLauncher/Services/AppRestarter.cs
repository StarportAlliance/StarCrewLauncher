using Microsoft.Extensions.Logging;
using Microsoft.Windows.AppLifecycle;
using Windows.ApplicationModel.Core;

namespace StarportAlliance.StarCrewLauncher.Services;

internal sealed class AppRestarter : IAppRestarter
{
    private readonly ILogger<AppRestarter> _logger;

    public AppRestarter(ILogger<AppRestarter> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    public event EventHandler? RestartRequiredChanged;

    public bool IsRestartRequired { get; private set; }

    public void MarkRestartRequired()
    {
        if (IsRestartRequired)
        {
            return;
        }

        IsRestartRequired = true;
        RestartRequiredChanged?.Invoke(this, EventArgs.Empty);
    }

    public void DismissRestartRequired()
    {
        if (!IsRestartRequired)
        {
            return;
        }

        IsRestartRequired = false;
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
}
