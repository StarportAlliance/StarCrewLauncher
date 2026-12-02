using CommunityToolkit.Mvvm.Input;
using StarportAlliance.StarCrewLauncher.Features.Instances.Models;
using StarportAlliance.StarCrewLauncher.Platform;
using StarportAlliance.StarCrewLauncher.Shared.Abstractions;
using StarportAlliance.StarCrewLauncher.Shared.Models;
using StarportAlliance.StarCrewLauncher.Shared.Services;

namespace StarportAlliance.StarCrewLauncher.Features.Instances;

internal sealed partial class InstanceItemViewModel
{
    private readonly InstanceLauncher _launcher;
    private readonly ExternalLauncher _externalLauncher;
    private readonly INotificationService _notifications;
    private readonly AppStrings _strings;

    public InstanceItemViewModel(
        GameInstance instance,
        InstanceLauncher launcher,
        ExternalLauncher externalLauncher,
        INotificationService notifications,
        AppStrings strings
    )
    {
        ArgumentNullException.ThrowIfNull(instance);
        ArgumentNullException.ThrowIfNull(launcher);
        ArgumentNullException.ThrowIfNull(externalLauncher);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(strings);
        Instance = instance;
        _launcher = launcher;
        _externalLauncher = externalLauncher;
        _notifications = notifications;
        _strings = strings;
    }

    public GameInstance Instance { get; private set; }

    public string Name => Instance.Name;

    public string StateText => InstanceStateText.Get(_strings, Instance.State);

    public string Summary =>
        _strings.Format(
            "Instances_SummaryFormat",
            Instance.GameVersionLabel ?? _strings.GetString("Instances_UnknownVersion"),
            StateText,
            Instance.InstallDirectory
        );

    public bool CanLaunch => Instance.State == InstanceState.Ready;

    public event EventHandler<GameInstance>? RenameRequested;

    public event EventHandler<GameInstance>? DeleteRequested;

    public event EventHandler<GameInstance>? DetailsRequested;

    [RelayCommand]
    private async Task LaunchAsync()
    {
        if (!CanLaunch)
        {
            _notifications.Notify(
                _strings.GetString("Instances_NotReadyToLaunch"),
                null,
                NotificationSeverity.Warning
            );
            return;
        }

        try
        {
            LaunchOutcome outcome = await _launcher.LaunchAsync(Instance);
            _notifications.Notify(
                outcome.Message,
                null,
                outcome.IsSuccess ? NotificationSeverity.Success : NotificationSeverity.Error
            );
        }
        catch (OperationCanceledException)
        {
            throw;
        }
    }

    [RelayCommand]
    private async Task OpenFolderAsync()
    {
        try
        {
            await _externalLauncher.OpenFolderAsync(Instance.InstallDirectory);
        }
        catch (Exception ex)
        {
            _notifications.Notify(
                _strings.Format("Instances_OpenFolderFailedFormat", ex.Message),
                null,
                NotificationSeverity.Error
            );
        }
    }

    [RelayCommand]
    private void RequestRename() => RenameRequested?.Invoke(this, Instance);

    [RelayCommand]
    private void RequestDelete() => DeleteRequested?.Invoke(this, Instance);

    [RelayCommand]
    private void RequestDetails() => DetailsRequested?.Invoke(this, Instance);
}
