using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StarportAlliance.StarCrewLauncher.Features.About.Models;
using StarportAlliance.StarCrewLauncher.Platform;
using StarportAlliance.StarCrewLauncher.Shared.Abstractions;
using StarportAlliance.StarCrewLauncher.Shared.Models;
using StarportAlliance.StarCrewLauncher.Shared.Services;

namespace StarportAlliance.StarCrewLauncher.Features.About;

internal sealed partial class AboutViewModel : ObservableObject
{
    private readonly AppUpdater _updater;
    private readonly INotificationService _notifications;
    private readonly AppStrings _strings;

    public AboutViewModel(
        AppUpdater updater,
        INotificationService notifications,
        AppStrings strings
    )
    {
        ArgumentNullException.ThrowIfNull(updater);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(strings);
        _updater = updater;
        _notifications = notifications;
        _strings = strings;
    }

    public string VersionDescription => _strings.Format("About_VersionFormat", AppInfo.Version);

    public event EventHandler<string>? UpdateAvailable;

    public static Task OpenUriAsync(string uri) => ExternalLauncher.OpenUriAsync(uri);

    [RelayCommand]
    private async Task CheckUpdateAsync()
    {
        UpdateCheckResult check = await _updater.CheckOnlyAsync();
        if (check.State != UpdateState.Available || check.AvailableVersion is null)
        {
            NotificationSeverity severity = check.State switch
            {
                UpdateState.UpToDate => NotificationSeverity.Success,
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
