using System.Globalization;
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
    private readonly ExternalLauncher _externalLauncher;
    private readonly INotificationService _notifications;
    private readonly INavigationService _navigation;
    private readonly AppStrings _strings;
    private readonly ByteFormatter _byteFormatter;

    public InstancesViewModel(
        InstanceCatalog instances,
        LauncherSettingsStore settings,
        ExternalLauncher externalLauncher,
        INotificationService notifications,
        INavigationService navigation,
        AppStrings strings,
        ByteFormatter byteFormatter
    )
    {
        ArgumentNullException.ThrowIfNull(instances);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(externalLauncher);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(strings);
        ArgumentNullException.ThrowIfNull(byteFormatter);
        _instances = instances;
        _settings = settings;
        _externalLauncher = externalLauncher;
        _notifications = notifications;
        _navigation = navigation;
        _strings = strings;
        _byteFormatter = byteFormatter;

        Items = [];
        HasInstances = false;
        DetailStorageText = string.Empty;
        Reload();
    }

    [ObservableProperty]
    public partial IReadOnlyList<InstanceItemViewModel> Items { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoInstances))]
    public partial bool HasInstances { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DetailTitle))]
    [NotifyPropertyChangedFor(nameof(DetailLastLaunchedText))]
    public partial InstanceItemViewModel? SelectedItem { get; set; }

    [ObservableProperty]
    public partial string DetailStorageText { get; set; }

    public GameInstance? SelectedInstance => SelectedItem?.Instance;

    public bool HasNoInstances => !HasInstances;

    public string DetailTitle => SelectedItem?.Name ?? string.Empty;

    public string DetailLastLaunchedText =>
        SelectedInstance
            ?.LastLaunchedAt?.ToLocalTime()
            .ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)
        ?? _strings.GetString("Instances_NeverLaunched");

    partial void OnSelectedItemChanged(InstanceItemViewModel? value)
    {
        if (value is null)
        {
            DetailStorageText = string.Empty;
            return;
        }

        _ = LoadStorageSizeAsync(value.Instance);
    }

    private async Task LoadStorageSizeAsync(GameInstance instance)
    {
        DetailStorageText = _strings.GetString("Instances_DetailStorageComputing");

        long? bytes = await Task.Run(() => MeasureDirectory(instance.InstallDirectory));
        if (
            !string.Equals(
                SelectedInstance?.InstallDirectory,
                instance.InstallDirectory,
                StringComparison.OrdinalIgnoreCase
            )
        )
        {
            return;
        }

        DetailStorageText = bytes is { } size ? _byteFormatter.Describe(size) : "—";
    }

    private static long? MeasureDirectory(string directory)
    {
        try
        {
            long total = 0;
            foreach (
                string file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
            )
            {
                try
                {
                    total += new FileInfo(file).Length;
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }

            return total;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    public void Reload()
    {
        List<InstanceItemViewModel> list = [];
        foreach (GameInstance instance in _instances.Load())
        {
            list.Add(new InstanceItemViewModel(instance, _strings));
        }

        Items = list;
        HasInstances = list.Count > 0;
    }

    public void SelectInstance(GameInstance instance)
    {
        ArgumentNullException.ThrowIfNull(instance);
        SelectedItem = new InstanceItemViewModel(
            _instances
                .Load()
                .FirstOrDefault(i =>
                    string.Equals(i.Name, instance.Name, StringComparison.OrdinalIgnoreCase)
                )
                ?? instance,
            _strings
        );
    }

    [RelayCommand]
    private void GoDownload() => _navigation.NavigateTo(NavigationTarget.Download);

    [RelayCommand]
    private async Task OpenFolderAsync()
    {
        if (SelectedInstance is not { } instance)
        {
            return;
        }

        try
        {
            await _externalLauncher.OpenFolderAsync(instance.InstallDirectory);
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

    public async Task<bool> ConfirmDeleteAsync()
    {
        if (SelectedInstance is not { } instance)
        {
            return false;
        }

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
            return false;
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
        SelectedItem = null;
        _notifications.Notify(
            _strings.Format("Instances_RemovedFormat", instance.Name),
            null,
            NotificationSeverity.Informational
        );
        return true;
    }

    public void ConfirmRename(string newName)
    {
        if (SelectedInstance is not { } instance)
        {
            return;
        }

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
        GameInstance renamed = instance with
        {
            Name = candidate,
            InstallDirectory = Path.Combine(
                Path.GetDirectoryName(instance.InstallDirectory) ?? string.Empty,
                candidate
            ),
        };
        SelectedItem = new InstanceItemViewModel(
            _instances
                .Load()
                .FirstOrDefault(i =>
                    string.Equals(i.Name, candidate, StringComparison.OrdinalIgnoreCase)
                )
                ?? renamed,
            _strings
        );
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
