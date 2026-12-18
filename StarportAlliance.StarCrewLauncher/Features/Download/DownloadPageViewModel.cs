using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StarportAlliance.StarCrewLauncher.Features.Download.Models;
using StarportAlliance.StarCrewLauncher.Features.Instances;
using StarportAlliance.StarCrewLauncher.Shared.Abstractions;
using StarportAlliance.StarCrewLauncher.Shared.Models;
using StarportAlliance.StarCrewLauncher.Shared.Services;
using StarportAlliance.StarCrewLauncher.Shared.Settings;

namespace StarportAlliance.StarCrewLauncher.Features.Download;

internal sealed partial class DownloadPageViewModel : ObservableObject
{
    private readonly LauncherSettingsStore _settings;
    private readonly InstanceCatalog _instances;
    private readonly GameVersionCatalog _catalog;
    private readonly SteamLoginManager _loginManager;
    private readonly DownloadCoordinator _coordinator;
    private readonly SddClient _sdd;
    private readonly INotificationService _notifications;
    private readonly AppStrings _strings;
    private readonly ByteFormatter _byteFormatter;
    private CancellationTokenSource? _sessionCheckCts;
    private Task<bool>? _sessionCheck;
    private bool _loginExpired;

    public DownloadPageViewModel(
        LauncherSettingsStore settings,
        InstanceCatalog instances,
        GameVersionCatalog catalog,
        SteamLoginManager loginManager,
        DownloadCoordinator coordinator,
        SddClient sdd,
        INotificationService notifications,
        AppStrings strings,
        ByteFormatter byteFormatter
    )
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(instances);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(loginManager);
        ArgumentNullException.ThrowIfNull(coordinator);
        ArgumentNullException.ThrowIfNull(sdd);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(strings);
        ArgumentNullException.ThrowIfNull(byteFormatter);
        _settings = settings;
        _instances = instances;
        _catalog = catalog;
        _loginManager = loginManager;
        _coordinator = coordinator;
        _sdd = sdd;
        _notifications = notifications;
        _strings = strings;
        _byteFormatter = byteFormatter;

        AccountName = _settings.Load().SteamAccountName;
        Items = [];
        _ = LoadVersionsAsync(forceRefresh: false);
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FilteredItems))]
    public partial IReadOnlyList<GameVersionEntry> Items { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FilteredItems))]
    public partial string? SearchText { get; set; }

    public IReadOnlyList<VersionItemViewModel> FilteredItems =>
        [
            .. Items
                .Where(v =>
                    string.IsNullOrWhiteSpace(SearchText)
                    || v.VersionLabel.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                )
                .Select(v => new VersionItemViewModel(
                    v,
                    FormatPublishedText(v),
                    _strings.GetString("Common_Install")
                )),
        ];

    private string FormatPublishedText(GameVersionEntry version)
    {
        string publishedAt = version
            .PublishedAt.ToLocalTime()
            .ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        return version.SizeBytes is { } size && size > 0
            ? _strings.Format(
                "DownloadBase_PublishedAtWithSizeFormat",
                publishedAt,
                _byteFormatter.Describe(size)
            )
            : _strings.Format("DownloadBase_PublishedAtFormat", publishedAt);
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AccountLabel))]
    [NotifyPropertyChangedFor(nameof(NeedsLogin))]
    [NotifyPropertyChangedFor(nameof(CanStartInstall))]
    public partial string? AccountName { get; set; }

    public string AccountLabel => AccountName ?? _strings.GetString("Download_NotLoggedIn");

    [ObservableProperty]
    public partial bool IsBusy { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCatalogUpdatedAt))]
    public partial string? CatalogUpdatedAtText { get; set; }

    public bool HasCatalogUpdatedAt => CatalogUpdatedAtText is not null;

    [ObservableProperty]
    public partial GameVersionEntry? SelectedVersion { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStartInstall))]
    public partial string InstanceName { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasInstanceNameError))]
    [NotifyPropertyChangedFor(nameof(CanStartInstall))]
    public partial string? InstanceNameError { get; set; }

    public bool HasInstanceNameError => InstanceNameError is not null;

    public bool NeedsLogin => string.IsNullOrWhiteSpace(AccountName);

    public bool CanStartInstall =>
        !NeedsLogin && !string.IsNullOrWhiteSpace(InstanceName) && !HasInstanceNameError;

    public bool SelectVersion(VersionItemViewModel item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (NeedsLogin)
        {
            return false;
        }

        SelectedVersion = item.Entry;
        string baseName = _strings.GetString("Install_DefaultInstanceName");
        string name = baseName;
        for (int index = 2; _instances.IsNameTaken(name); index++)
        {
            name = $"{baseName} {index}";
        }

        InstanceName = name;
        return true;
    }

    partial void OnInstanceNameChanged(string value) =>
        InstanceNameError = ValidateInstanceName(value);

    private string? ValidateInstanceName(string value)
    {
        string candidate = InstanceNaming.Normalize(value);
        InstanceNameIssue issue = InstanceNaming.Validate(candidate);
        if (issue != InstanceNameIssue.None)
        {
            return InstanceNameText.Describe(_strings, issue);
        }

        return _instances.IsNameTaken(candidate)
            ? _strings.GetString("Install_InstanceNameDuplicate")
            : null;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(RefreshLabelOpacity))]
    public partial bool IsRefreshing { get; set; }

    public double RefreshLabelOpacity => IsRefreshing ? 0 : 1;

    [RelayCommand]
    private async Task RefreshAsync() => await LoadVersionsAsync(forceRefresh: true);

    private async Task LoadVersionsAsync(bool forceRefresh)
    {
        IsRefreshing = true;
        try
        {
            VersionCatalogLoadResult result = await _catalog.LoadAsync(forceRefresh: forceRefresh);
            Items = result.Catalog.Versions;
            CatalogUpdatedAtText = _strings.Format(
                "DownloadBase_UpdatedAtFormat",
                result
                    .WrittenAt.ToLocalTime()
                    .ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
            );
        }
        catch (Exception)
        {
            Items = [];
            CatalogUpdatedAtText = null;
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    public async Task<SteamLoginOutcome> LoginWithQrAsync(
        IProgress<SddQrCode>? qr = null,
        CancellationToken cancellationToken = default
    )
    {
        ResetSessionCheck();
        IsBusy = true;
        try
        {
            SteamLoginOutcome outcome = await _loginManager.LoginWithQrAsync(qr, cancellationToken);
            if (outcome.IsSuccess)
            {
                AccountName = outcome.AccountName;
                _notifications.Notify(
                    _strings.Format("Download_LoggedInFormat", outcome.AccountName),
                    null,
                    NotificationSeverity.Success
                );
            }
            else if (!cancellationToken.IsCancellationRequested)
            {
                _notifications.Notify(
                    _strings.Format(
                        "Download_LoginFailedFormat",
                        outcome.ErrorMessage ?? _strings.GetString("Download_UnknownError")
                    ),
                    null,
                    NotificationSeverity.Error
                );
            }

            return outcome;
        }
        catch (OperationCanceledException)
        {
            return new SteamLoginOutcome(false, null, _strings.GetString("Download_Cancelled"));
        }
        finally
        {
            IsBusy = false;
        }
    }

    public Task<bool> ValidateSessionAsync(CancellationToken cancellationToken = default)
    {
        if (_sessionCheck is { } inFlight)
        {
            return inFlight;
        }

        Task<bool> task = ValidateSessionCoreAsync(cancellationToken);
        if (task.IsCompleted)
        {
            return task;
        }

        _sessionCheck = task;
        _ = task.ContinueWith(
            _ =>
            {
                if (ReferenceEquals(_sessionCheck, task))
                {
                    _sessionCheck = null;
                }
            },
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default
        );
        return task;
    }

    public void CancelSessionCheck()
    {
        _sessionCheckCts?.Cancel();
        _sessionCheckCts = null;
        _sessionCheck = null;
    }

    public bool ConsumeLoginExpiredPrompt()
    {
        bool expired = _loginExpired;
        _loginExpired = false;
        return expired;
    }

    private void ResetSessionCheck()
    {
        CancelSessionCheck();
        _loginExpired = false;
    }

    private async Task<bool> ValidateSessionCoreAsync(CancellationToken cancellationToken)
    {
        using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken
        );
        _sessionCheckCts = cts;
        try
        {
            string? accountName = AccountName;
            if (string.IsNullOrWhiteSpace(accountName))
            {
                SddAuthStatus local = await _sdd.GetAuthStatusAsync(
                    null,
                    online: false,
                    cancellationToken: cts.Token
                );
                if (!local.Checked)
                {
                    return false;
                }

                if (!local.HasCredentials)
                {
                    _loginExpired = false;
                    return true;
                }

                ApplyAccountName(local.AccountName);
                accountName = local.AccountName;
            }

            if (string.IsNullOrWhiteSpace(accountName))
            {
                return false;
            }

            SddAuthStatus status = await _sdd.GetAuthStatusAsync(
                accountName,
                online: true,
                cancellationToken: cts.Token
            );
            if (!status.Checked)
            {
                return false;
            }

            if (status is { HasCredentials: true, AccountName: not null })
            {
                ApplyAccountName(status.AccountName);
                return false;
            }

            ClearAccount();
            _sdd.InvalidateAuthCache();
            _loginExpired = true;
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        finally
        {
            if (ReferenceEquals(_sessionCheckCts, cts))
            {
                _sessionCheckCts = null;
            }
        }
    }

    private void ApplyAccountName(string? accountName)
    {
        if (string.IsNullOrWhiteSpace(accountName))
        {
            return;
        }

        bool changed = !string.Equals(AccountName, accountName, StringComparison.Ordinal);
        AccountName = accountName;
        if (changed)
        {
            _settings.Save(_settings.Load() with { SteamAccountName = accountName });
        }
    }

    private void ClearAccount()
    {
        AccountName = null;
        _settings.Save(_settings.Load() with { SteamAccountName = null });
    }

    public async Task LogoutAsync()
    {
        ResetSessionCheck();
        await _sdd.LogoutAsync();
        LauncherSettings settings = _settings.Load();
        _settings.Save(settings with { SteamAccountName = null });
        AccountName = null;
        _notifications.Notify(
            _strings.GetString("Download_LoggedOutToast"),
            null,
            NotificationSeverity.Informational
        );
    }

    public async Task<GameInstallResult> InstallAsync(
        GameVersionEntry version,
        string instanceName,
        IProgress<DownloadProgressInfo>? externalProgress = null,
        CancellationToken cancellationToken = default
    )
    {
        if (string.IsNullOrWhiteSpace(AccountName))
        {
            return new GameInstallResult(false, _strings.GetString("Download_LoginRequired"));
        }

        string normalizedName = instanceName?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(normalizedName))
        {
            return new GameInstallResult(false, _strings.GetString("Download_InstanceNameEmpty"));
        }

        string? nameError = ValidateInstanceName(normalizedName);
        if (nameError is not null)
        {
            return new GameInstallResult(false, nameError);
        }

        IsBusy = true;

        try
        {
            GameInstallResult result = await _coordinator.InstallAsync(
                normalizedName,
                version,
                externalProgress,
                cancellationToken
            );

            if (result.IsSuccess)
            {
                _notifications.Notify(result.Message, null, NotificationSeverity.Success);
            }
            else
            {
                _notifications.Notify(result.Message, null, NotificationSeverity.Error);
            }

            return result;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
