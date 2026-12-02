using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StarportAlliance.StarCrewLauncher.Features.Instances.Models;
using StarportAlliance.StarCrewLauncher.Platform;
using StarportAlliance.StarCrewLauncher.Shared.Abstractions;
using StarportAlliance.StarCrewLauncher.Shared.Models;
using StarportAlliance.StarCrewLauncher.Shared.Services;
using StarportAlliance.StarCrewLauncher.Shared.Settings;

namespace StarportAlliance.StarCrewLauncher.Features.Instances;

internal sealed partial class InstancesViewModel : ObservableObject
{
    private readonly InstanceCatalog _instances;
    private readonly LauncherSettingsStore _settings;
    private readonly InstanceLauncher _launcher;
    private readonly ExternalLauncher _externalLauncher;
    private readonly INotificationService _notifications;
    private readonly INavigationService _navigation;
    private readonly AppStrings _strings;

    public InstancesViewModel(
        InstanceCatalog instances,
        LauncherSettingsStore settings,
        InstanceLauncher launcher,
        ExternalLauncher externalLauncher,
        INotificationService notifications,
        INavigationService navigation,
        AppStrings strings
    )
    {
        ArgumentNullException.ThrowIfNull(instances);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(launcher);
        ArgumentNullException.ThrowIfNull(externalLauncher);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(strings);
        _instances = instances;
        _settings = settings;
        _launcher = launcher;
        _externalLauncher = externalLauncher;
        _notifications = notifications;
        _navigation = navigation;
        _strings = strings;

        Items = [];
        HasInstances = false;
        Reload();
    }

    [ObservableProperty]
    public partial IReadOnlyList<InstanceItemViewModel> Items { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoInstances))]
    public partial bool HasInstances { get; set; }

    public bool HasNoInstances => !HasInstances;

    public event EventHandler<GameInstance>? RenameRequested;

    public event EventHandler<GameInstance>? DeleteRequested;

    public event EventHandler<GameInstance>? DetailsRequested;

    public void Reload()
    {
        List<InstanceItemViewModel> list = [];
        foreach (GameInstance instance in _instances.Load())
        {
            InstanceItemViewModel item = new(
                instance,
                _launcher,
                _externalLauncher,
                _notifications,
                _strings
            );
            item.RenameRequested += (_, inst) => RenameRequested?.Invoke(this, inst);
            item.DeleteRequested += (_, inst) => DeleteRequested?.Invoke(this, inst);
            item.DetailsRequested += (_, inst) => DetailsRequested?.Invoke(this, inst);
            list.Add(item);
        }

        Items = list;
        HasInstances = list.Count > 0;
    }

    [RelayCommand]
    private void GoDownload() => _navigation.NavigateTo(NavigationTarget.Download);

    public async Task ConfirmDeleteAsync(GameInstance instance)
    {
        ArgumentNullException.ThrowIfNull(instance);

        try
        {
            await Task.Run(() => _instances.Delete(instance));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _notifications.Notify(
                _strings.Format("Instances_DeleteFailedFormat", ex.Message),
                null,
                NotificationSeverity.Error
            );
            return;
        }

        LauncherSettings settings = _settings.Load();
        if (
            string.Equals(
                settings.LastInstanceName,
                instance.Name,
                StringComparison.OrdinalIgnoreCase
            )
        )
        {
            _settings.Save(settings with { LastInstanceName = null });
        }

        Reload();
        _notifications.Notify(
            _strings.Format("Instances_RemovedFormat", instance.Name),
            null,
            NotificationSeverity.Informational
        );
    }

    public void ConfirmRename(GameInstance instance, string newName)
    {
        ArgumentNullException.ThrowIfNull(instance);

        string candidate = InstanceNaming.Normalize(newName);
        InstanceNameIssue issue = InstanceNaming.Validate(candidate);
        if (issue != InstanceNameIssue.None)
        {
            _notifications.Notify(DescribeRenameIssue(issue), null, NotificationSeverity.Error);
            return;
        }

        if (string.Equals(instance.Name, candidate, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (_instances.IsNameTaken(candidate))
        {
            _notifications.Notify(
                _strings.GetString("Instances_RenameDuplicate"),
                null,
                NotificationSeverity.Error
            );
            return;
        }

        try
        {
            _instances.Rename(instance, candidate);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _notifications.Notify(
                _strings.Format("Instances_RenameFailedFormat", ex.Message),
                null,
                NotificationSeverity.Error
            );
            return;
        }

        LauncherSettings settings = _settings.Load();
        if (
            string.Equals(
                settings.LastInstanceName,
                instance.Name,
                StringComparison.OrdinalIgnoreCase
            )
        )
        {
            _settings.Save(settings with { LastInstanceName = candidate });
        }

        Reload();
        _notifications.Notify(
            _strings.Format("Instances_RenamedFormat", candidate),
            null,
            NotificationSeverity.Success
        );
    }

    private string DescribeRenameIssue(InstanceNameIssue issue) =>
        issue switch
        {
            InstanceNameIssue.Empty => _strings.GetString("Instances_RenameEmpty"),
            InstanceNameIssue.InvalidCharacters => _strings.GetString("Instances_RenameInvalid"),
            InstanceNameIssue.ReservedName => _strings.GetString("Instances_RenameReserved"),
            InstanceNameIssue.TooLong => _strings.GetString("Instances_RenameTooLong"),
            _ => _strings.GetString("Launch_Failed"),
        };
}
