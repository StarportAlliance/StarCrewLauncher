using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StarportAlliance.StarCrewLauncher.Features.Instances;
using StarportAlliance.StarCrewLauncher.Features.Instances.Models;
using StarportAlliance.StarCrewLauncher.Shared.Abstractions;
using StarportAlliance.StarCrewLauncher.Shared.Models;
using StarportAlliance.StarCrewLauncher.Shared.Services;
using StarportAlliance.StarCrewLauncher.Shared.Settings;
using StarportAlliance.StarCrewLauncher.Shared.Theme;

namespace StarportAlliance.StarCrewLauncher.Features.Home;

internal sealed partial class HomeViewModel : ObservableObject
{
    private readonly InstanceCatalog _instances;
    private readonly LauncherSettingsStore _settings;
    private readonly InstanceLauncher _launcher;
    private readonly INavigationService _navigation;
    private readonly INotificationService _notifications;
    private readonly AppStrings _strings;
    private readonly ThemeSettings _themeSettings;

    public HomeViewModel(
        InstanceCatalog instances,
        LauncherSettingsStore settings,
        InstanceLauncher launcher,
        INavigationService navigation,
        INotificationService notifications,
        AppStrings strings,
        ThemeSettings themeSettings
    )
    {
        ArgumentNullException.ThrowIfNull(instances);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(launcher);
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(strings);
        ArgumentNullException.ThrowIfNull(themeSettings);
        _instances = instances;
        _settings = settings;
        _launcher = launcher;
        _navigation = navigation;
        _notifications = notifications;
        _strings = strings;
        _themeSettings = themeSettings;

        LauncherSettings launcherSettings = _settings.Load();
        Instances = _instances.Load();
        SelectedInstance =
            Instances.FirstOrDefault(i =>
                string.Equals(
                    i.Name,
                    launcherSettings.LastInstanceName,
                    StringComparison.OrdinalIgnoreCase
                )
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
    private void GoDownload() => _navigation.NavigateTo(NavigationTarget.Download);

    [RelayCommand]
    private async Task LaunchAsync()
    {
        if (!HasInstances)
        {
            GoDownload();
            return;
        }

        GameInstance target = SelectedInstance ?? Instances[0];
        SelectedInstance = target;

        LaunchOutcome outcome = await _launcher.LaunchAsync(target);
        if (outcome.IsSuccess)
        {
            _notifications.Notify(outcome.Message, null, NotificationSeverity.Success);
            PersistLaunch(target);
        }
        else
        {
            _notifications.Notify(outcome.Message, null, NotificationSeverity.Error);
        }
    }

    partial void OnSelectedInstanceChanged(GameInstance? value)
    {
        if (value is null)
        {
            return;
        }

        LauncherSettings launcherSettings = _settings.Load();
        if (!string.Equals(launcherSettings.LastInstanceName, value.Name, StringComparison.Ordinal))
        {
            _settings.Save(launcherSettings with { LastInstanceName = value.Name });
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
        LauncherSettings launcherSettings = _settings.Load();
        if (
            !string.Equals(
                launcherSettings.LastInstanceName,
                instance.Name,
                StringComparison.Ordinal
            )
        )
        {
            _settings.Save(launcherSettings with { LastInstanceName = instance.Name });
        }

        GameInstance updated = instance with { LastLaunchedAt = DateTimeOffset.UtcNow };
        Instances =
        [
            .. Instances.Select(i =>
                string.Equals(i.Name, instance.Name, StringComparison.OrdinalIgnoreCase)
                    ? updated
                    : i
            ),
        ];
        SelectedInstance = updated;
    }
}
