using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using StarCrewLauncher.Features.Instances;
using StarCrewLauncher.Features.Instances.Models;
using StarCrewLauncher.Platform;
using StarCrewLauncher.Shared.Abstractions;
using StarCrewLauncher.Shared.Models;
using StarCrewLauncher.Shared.Services;
using StarCrewLauncher.Shared.Settings;
using StarCrewLauncher.Shared.Theme;

namespace StarCrewLauncher.Features.Home;

internal sealed partial class HomeViewModel : ObservableObject
{
    private const string SteamDownloadUrl = "https://store.steampowered.com/about/";

    private readonly InstanceCatalog _instances;
    private readonly LauncherSettings _settings;
    private readonly InstanceLauncher _launcher;
    private readonly INavigationService _navigation;
    private readonly INotificationService _notifications;
    private readonly AppStrings _strings;
    private readonly ThemeSettings _themeSettings;
    private readonly ExternalLauncher _externalLauncher;
    private readonly ILogger<HomeViewModel> _logger;

    public HomeViewModel(
        InstanceCatalog instances,
        LauncherSettings settings,
        InstanceLauncher launcher,
        INavigationService navigation,
        INotificationService notifications,
        AppStrings strings,
        ThemeSettings themeSettings,
        ExternalLauncher externalLauncher,
        ILogger<HomeViewModel> logger
    )
    {
        ArgumentNullException.ThrowIfNull(instances);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(launcher);
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(strings);
        ArgumentNullException.ThrowIfNull(themeSettings);
        ArgumentNullException.ThrowIfNull(externalLauncher);
        ArgumentNullException.ThrowIfNull(logger);
        _instances = instances;
        _settings = settings;
        _launcher = launcher;
        _navigation = navigation;
        _notifications = notifications;
        _strings = strings;
        _themeSettings = themeSettings;
        _externalLauncher = externalLauncher;
        _logger = logger;

        Instances = _instances.Load();
        SelectedInstance = Instances.FirstOrDefault(i =>
            Guid.TryParse(_settings.LastInstanceId, out Guid lastId) && i.Id == lastId
        ) ?? (Instances.Count > 0 ? Instances[0] : null);
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasInstances))]
    [NotifyPropertyChangedFor(nameof(HasNoInstances))]
    [NotifyPropertyChangedFor(nameof(LaunchButtonText))]
    [NotifyPropertyChangedFor(nameof(LaunchButtonGlyph))]
    public partial IReadOnlyList<GameInstance> Instances { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HeaderText))]
    public partial GameInstance? SelectedInstance { get; set; }

    public bool HasInstances => Instances.Count > 0;

    public bool HasNoInstances => !HasInstances;

    public bool HomeComponentMask => _themeSettings.HomeComponentMask;

    public string LaunchButtonText =>
        HasInstances
            ? _strings.GetString("Common_LaunchGame")
            : _strings.GetString("Home_DownloadGame");

    public string LaunchButtonGlyph => HasInstances ? "\uF5B0" : "\uE896";

    public double LaunchButtonHeight => GetLaunchButtonMetrics().Height;

    public double LaunchButtonFontSize => GetLaunchButtonMetrics().FontSize;

    public double LaunchButtonIconSize => GetLaunchButtonMetrics().IconSize;

    public double LaunchButtonHorizontalPadding => GetLaunchButtonMetrics().HorizontalPadding;

    public double LaunchButtonSpacing => GetLaunchButtonMetrics().Spacing;

    public string HeaderText =>
        SelectedInstance?.Name ?? _strings.GetString("Home_NoInstanceSelected");

    [RelayCommand]
    private void GoDownload() => OpenDownload();

    public void OpenDownload() => _navigation.NavigateTo(NavigationTarget.Download);

    public GameInstance PrepareLaunchTarget()
    {
        GameInstance target = SelectedInstance ?? Instances[0];
        SelectedInstance = target;
        return target;
    }

    public Task<LaunchOutcome> RunLaunchAsync(
        GameInstance target,
        IProgress<LaunchProgressInfo> progress,
        CancellationToken cancellationToken
    ) => _launcher.LaunchAsync(target, progress, cancellationToken);

    public void CompleteLaunch(GameInstance target, LaunchOutcome outcome, Action retryLaunch)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(outcome);
        ArgumentNullException.ThrowIfNull(retryLaunch);

        if (outcome.IsCancelled)
        {
            return;
        }

        if (outcome.IsSuccess)
        {
            PersistLaunch(target);
            _notifications.Notify(outcome.Message, null, NotificationSeverity.Success);
            return;
        }

        NotificationAction action = ResolveFailureAction(outcome.FailureKind, target, retryLaunch);
        _notifications.Notify(
            _strings.GetString("Launch_FailedTitle"),
            outcome.Message,
            NotificationSeverity.Error,
            action
        );
    }

    public void NotifyUnexpectedLaunchFailure()
    {
        _notifications.Notify(
            _strings.GetString("Launch_FailedTitle"),
            _strings.GetString("Launch_ProcessStartFailed"),
            NotificationSeverity.Error,
            new NotificationAction(_strings.GetString("Launch_ViewLogsAction"), () =>
                _ = OpenFolderForNotificationAsync(AppPaths.LogDirectory)
            )
        );
    }

    partial void OnSelectedInstanceChanged(GameInstance? value)
    {
        if (value is null)
        {
            return;
        }

        string lastId = InstanceLayout.FormatId(value.Id);
        if (!string.Equals(_settings.LastInstanceId, lastId, StringComparison.Ordinal))
        {
            _settings.LastInstanceId = lastId;
        }
    }

    private NotificationAction ResolveFailureAction(
        LaunchFailureKind failureKind,
        GameInstance target,
        Action retryLaunch
    ) =>
        failureKind switch
        {
            LaunchFailureKind.SteamStartFailed => new NotificationAction(
                _strings.GetString("Launch_RetryAction"),
                retryLaunch
            ),
            LaunchFailureKind.SteamNotFound => new NotificationAction(
                _strings.GetString("Launch_DownloadSteamAction"),
                () => _ = OpenSteamDownloadAsync()
            ),
            LaunchFailureKind.GameFileMissing or LaunchFailureKind.NotReady =>
                new NotificationAction(_strings.GetString("Launch_OpenInstanceAction"), () =>
                    _ = OpenFolderForNotificationAsync(target.InstallDirectory)
                ),
            _ => new NotificationAction(_strings.GetString("Launch_ViewLogsAction"), () =>
                _ = OpenFolderForNotificationAsync(AppPaths.LogDirectory)
            ),
        };

    private async Task OpenSteamDownloadAsync()
    {
        try
        {
            await ExternalLauncher.OpenUriAsync(SteamDownloadUrl);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "打开 Steam 下载页面失败");
            _notifications.Notify(
                _strings.GetString("Launch_Failed"),
                null,
                NotificationSeverity.Error
            );
        }
    }

    private async Task OpenFolderForNotificationAsync(string path)
    {
        try
        {
            await _externalLauncher.OpenFolderAsync(path);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "打开目录失败：{Path}", path);
            _notifications.Notify(
                _strings.GetString("Launch_Failed"),
                null,
                NotificationSeverity.Error
            );
        }
    }

    private (
        double Height,
        double FontSize,
        double IconSize,
        double HorizontalPadding,
        double Spacing
    ) GetLaunchButtonMetrics() =>
        _themeSettings.HomeLaunchButtonSize switch
        {
            LaunchButtonSize.Medium => (40, 18, 16, 20, 6),
            LaunchButtonSize.ExtraLarge => (64, 26, 24, 36, 10),
            _ => (52, 22, 20, 28, 8),
        };

    private void PersistLaunch(GameInstance instance)
    {
        string lastId = InstanceLayout.FormatId(instance.Id);
        if (!string.Equals(_settings.LastInstanceId, lastId, StringComparison.Ordinal))
        {
            _settings.LastInstanceId = lastId;
        }

        GameInstance updated = instance with { LastLaunchedAt = DateTimeOffset.UtcNow };
        Instances = Instances.Select(i => i.Id == instance.Id ? updated : i).ToList();
        SelectedInstance = updated;
    }
}
