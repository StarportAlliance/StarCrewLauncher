using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using StarCrewLauncher.Features.Instances.Models;
using StarCrewLauncher.Platform;
using StarCrewLauncher.Shared.Abstractions;
using StarCrewLauncher.Shared.Models;
using StarCrewLauncher.Shared.Services;
using StarCrewLauncher.Shared.Settings;

namespace StarCrewLauncher.Features.Instances;

internal sealed partial class InstancesViewModel : ObservableObject
{
    private readonly InstanceCatalog _instances;
    private readonly LauncherSettings _settings;
    private readonly ExternalLauncher _externalLauncher;
    private readonly INotificationService _notifications;
    private readonly INavigationService _navigation;
    private readonly AppStrings _strings;
    private readonly ByteFormatter _byteFormatter;
    private readonly ILogger<InstancesViewModel> _logger;

    public InstancesViewModel(
        InstanceCatalog instances,
        LauncherSettings settings,
        ExternalLauncher externalLauncher,
        INotificationService notifications,
        INavigationService navigation,
        AppStrings strings,
        ByteFormatter byteFormatter,
        ILogger<InstancesViewModel> logger
    )
    {
        ArgumentNullException.ThrowIfNull(instances);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(externalLauncher);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(strings);
        ArgumentNullException.ThrowIfNull(byteFormatter);
        ArgumentNullException.ThrowIfNull(logger);
        _instances = instances;
        _settings = settings;
        _externalLauncher = externalLauncher;
        _notifications = notifications;
        _navigation = navigation;
        _strings = strings;
        _byteFormatter = byteFormatter;
        _logger = logger;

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
        IReadOnlyList<GameInstance> loaded;
        try
        {
            loaded = _instances.Load();
        }
        catch (Exception ex)
            when (ex is SqliteException or IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "读取实例列表失败");
            _notifications.Notify(
                _strings.Format("Instances_LoadFailedFormat", ex.Message),
                null,
                NotificationSeverity.Error
            );
            return;
        }

        List<InstanceItemViewModel> list = [];
        foreach (GameInstance instance in loaded)
        {
            list.Add(new InstanceItemViewModel(instance, _strings));
        }

        Items = list;
        HasInstances = list.Count > 0;
    }

    public void SelectInstance(GameInstance instance)
    {
        ArgumentNullException.ThrowIfNull(instance);
        Reload();
        SelectedItem = Items.FirstOrDefault(item => item.Instance.Id == instance.Id)
            ?? new InstanceItemViewModel(instance, _strings);
    }

    [RelayCommand]
    private void ToggleSelectedFavorite()
    {
        if (SelectedItem is { } item)
        {
            ToggleFavorite(item);
        }
    }

    public void ToggleFavorite(InstanceItemViewModel item)
    {
        ArgumentNullException.ThrowIfNull(item);
        bool target = !item.IsFavorite;
        try
        {
            _instances.SetFavorite(item.Instance, target);
        }
        catch (Exception ex)
            when (ex is IOException or UnauthorizedAccessException or SqliteException)
        {
            _notifications.Notify(
                _strings.Format("Instances_FavoriteFailedFormat", ex.Message),
                null,
                NotificationSeverity.Error
            );
            return;
        }

        List<InstanceItemViewModel> updated = [];
        foreach (InstanceItemViewModel existing in Items)
        {
            if (existing.Instance.Id == item.Instance.Id)
            {
                existing.IsFavorite = target;
            }
            updated.Add(existing);
        }
        item.IsFavorite = target;
        updated.Sort(
            (left, right) =>
                left.IsFavorite != right.IsFavorite
                    ? right.IsFavorite.CompareTo(left.IsFavorite)
                    : StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name)
        );
        Items = updated;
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
        catch (Exception ex)
            when (ex is IOException or UnauthorizedAccessException or SqliteException)
        {
            Reload();
            _notifications.Notify(
                _strings.Format("Instances_DeleteFailedFormat", ex.Message),
                null,
                NotificationSeverity.Error
            );
            return false;
        }

        if (
            string.Equals(
                _settings.LastInstanceId,
                InstanceLayout.FormatId(instance.Id),
                StringComparison.OrdinalIgnoreCase
            )
        )
        {
            _settings.LastInstanceId = null;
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

    public InstanceNameValidationResult ValidateRename(string? newName)
    {
        if (SelectedInstance is not { } instance)
        {
            return new InstanceNameValidationResult(null, true);
        }

        return InstanceNameValidator.Validate(
            _strings,
            _instances,
            newName,
            instance.Name,
            instance.Id
        );
    }

    public bool ConfirmRename(string newName)
    {
        if (SelectedInstance is not { } instance)
        {
            return false;
        }

        InstanceNameValidationResult validation = ValidateRename(newName);
        if (!validation.CanSubmit)
        {
            if (validation.ErrorMessage is { } error)
            {
                _notifications.Notify(error, null, NotificationSeverity.Error);
            }
            return false;
        }

        string candidate = InstanceNaming.Normalize(newName);
        try
        {
            _instances.Rename(instance, candidate);
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            _notifications.Notify(
                _strings.GetString("Install_InstanceNameDuplicate"),
                null,
                NotificationSeverity.Error
            );
            return false;
        }
        catch (Exception ex)
            when (ex is IOException or UnauthorizedAccessException or SqliteException)
        {
            _notifications.Notify(
                _strings.Format("Instances_RenameFailedFormat", ex.Message),
                null,
                NotificationSeverity.Error
            );
            return false;
        }

        Reload();
        GameInstance renamed = instance with { Name = candidate };
        SelectedItem = Items.FirstOrDefault(item => item.Instance.Id == instance.Id)
            ?? new InstanceItemViewModel(renamed, _strings);
        _notifications.Notify(
            _strings.Format("Instances_RenamedFormat", candidate),
            null,
            NotificationSeverity.Success
        );
        return true;
    }

    public CustomTagCheckResult ValidateCustomTag(string? value, string? currentTag = null)
    {
        if (SelectedInstance is not { } instance)
        {
            return new CustomTagCheckResult(CustomTagIssue.Empty, false);
        }

        return CustomTagRules.Validate(value, instance.CustomTags, currentTag);
    }

    public string? DescribeCustomTagIssue(CustomTagIssue issue) =>
        InstanceCustomTagText.Describe(_strings, issue);

    public bool ConfirmAddCustomTag(string value)
    {
        CustomTagCheckResult validation = ValidateCustomTag(value);
        if (!validation.CanSubmit)
        {
            NotifyCustomTagIssue(validation.Issue);
            return false;
        }

        if (SelectedInstance is not { } instance)
        {
            return false;
        }

        List<string> updated = [.. instance.CustomTags];
        updated.Add(CustomTagRules.Normalize(value));
        return ApplyCustomTags(updated);
    }

    public bool ConfirmEditCustomTag(string currentTag, string value)
    {
        if (SelectedInstance is not { } instance)
        {
            return false;
        }

        int index = -1;
        for (int i = 0; i < instance.CustomTags.Count; i++)
        {
            if (string.Equals(instance.CustomTags[i], currentTag, StringComparison.Ordinal))
            {
                index = i;
                break;
            }
        }

        if (index < 0)
        {
            return false;
        }

        CustomTagCheckResult validation = ValidateCustomTag(value, currentTag);
        if (!validation.CanSubmit)
        {
            NotifyCustomTagIssue(validation.Issue);
            return false;
        }

        List<string> updated = [.. instance.CustomTags];
        updated[index] = CustomTagRules.Normalize(value);
        return ApplyCustomTags(updated);
    }

    public bool RemoveCustomTag(string tag)
    {
        if (SelectedInstance is not { } instance)
        {
            return false;
        }

        List<string> updated = [];
        bool removed = false;
        foreach (string existing in instance.CustomTags)
        {
            if (!removed && string.Equals(existing, tag, StringComparison.Ordinal))
            {
                removed = true;
                continue;
            }

            updated.Add(existing);
        }

        return removed && ApplyCustomTags(updated);
    }

    private bool ApplyCustomTags(IReadOnlyList<string> updated)
    {
        if (SelectedItem is not { } selected)
        {
            return false;
        }

        try
        {
            _instances.UpdateCustomTags(selected.Instance, updated);
        }
        catch (Exception ex)
            when (ex is IOException or UnauthorizedAccessException or SqliteException)
        {
            _logger.LogWarning(ex, "保存实例 {Name} 的自定义标签失败", selected.Instance.Name);
            _notifications.Notify(
                _strings.Format("Instances_CustomTagsSaveFailedFormat", ex.Message),
                null,
                NotificationSeverity.Error
            );
            return false;
        }

        Guid id = selected.Instance.Id;
        foreach (InstanceItemViewModel item in Items)
        {
            if (item.Instance.Id == id)
            {
                item.UpdateCustomTags(updated);
            }
        }

        selected.UpdateCustomTags(updated);
        return true;
    }

    private void NotifyCustomTagIssue(CustomTagIssue issue)
    {
        if (DescribeCustomTagIssue(issue) is { } message)
        {
            _notifications.Notify(message, null, NotificationSeverity.Error);
        }
    }
}
