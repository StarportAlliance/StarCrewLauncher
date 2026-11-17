using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StarportAlliance.StarCrewLauncher.Models;
using StarportAlliance.StarCrewLauncher.Services;

namespace StarportAlliance.StarCrewLauncher.ViewModels;

internal sealed partial class AboutViewModel : ObservableObject
{
    private readonly AppUpdater _updater;
    private readonly IExternalLauncher _launcher;
    private readonly INotificationService _notifications;
    private readonly IAppInfo _appInfo;
    private readonly IAppStrings _strings;

    public AboutViewModel(
        AppUpdater updater,
        IExternalLauncher launcher,
        INotificationService notifications,
        IAppInfo appInfo,
        IAppStrings strings
    )
    {
        ArgumentNullException.ThrowIfNull(updater);
        ArgumentNullException.ThrowIfNull(launcher);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(appInfo);
        ArgumentNullException.ThrowIfNull(strings);
        _updater = updater;
        _launcher = launcher;
        _notifications = notifications;
        _appInfo = appInfo;
        _strings = strings;
    }

    public string VersionDescription =>
        _strings.Format(
            _appInfo.IsDevelopment ? "About_VersionFormatAlpha" : "About_VersionFormat",
            _appInfo.Version
        );

    public event EventHandler<string>? UpdateAvailable;

    public Task OpenUriAsync(string uri) => _launcher.OpenUriAsync(uri);

    [RelayCommand]
    private async Task CheckUpdateAsync()
    {
        UpdateCheckResult check = await _updater.CheckOnlyAsync();
        if (check.State != UpdateState.Available || check.AvailableVersion is null)
        {
            NotificationSeverity severity = check.State switch
            {
                UpdateState.UpToDate => NotificationSeverity.Success,
                UpdateState.NotInstalled => NotificationSeverity.Informational,
                _ => NotificationSeverity.Error,
            };
            _notifications.Notify(check.Message, null, severity);
            return;
        }

        UpdateAvailable?.Invoke(this, check.AvailableVersion);
    }

    public async Task OpenInstallerAsync(string version)
    {
        UpdateCheckResult opened = await _updater.OpenInstallerAsync(version);
        if (opened.State == UpdateState.Failed)
        {
            _notifications.Notify(opened.Message, null, NotificationSeverity.Error);
        }
    }
}
