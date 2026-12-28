using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using StarportAlliance.StarCrewLauncher.Features.Download.Models;
using StarportAlliance.StarCrewLauncher.Features.Instances;
using StarportAlliance.StarCrewLauncher.Features.Instances.Models;
using StarportAlliance.StarCrewLauncher.Shared.Services;
using StarportAlliance.StarCrewLauncher.Shared.Settings;

namespace StarportAlliance.StarCrewLauncher.Features.Download;

internal sealed class DownloadCoordinator
{
    private readonly LauncherSettings _settings;
    private readonly SddClient _sdd;
    private readonly InstanceCatalog _instances;
    private readonly string _instancesRoot;
    private readonly AppStrings _strings;
    private readonly ILogger<DownloadCoordinator> _logger;

    public DownloadCoordinator(
        LauncherSettings settings,
        SddClient sdd,
        InstanceCatalog instances,
        AppStrings strings,
        ILogger<DownloadCoordinator> logger
    )
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(sdd);
        ArgumentNullException.ThrowIfNull(instances);
        ArgumentNullException.ThrowIfNull(strings);
        ArgumentNullException.ThrowIfNull(logger);
        _settings = settings;
        _sdd = sdd;
        _instances = instances;
        _instancesRoot = AppPaths.InstancesDirectory;
        _strings = strings;
        _logger = logger;
    }

    public async Task<GameInstallResult> InstallAsync(
        string instanceName,
        GameVersionEntry version,
        IProgress<DownloadProgressInfo>? progress = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(version);

        string name = InstanceNaming.Normalize(instanceName);
        InstanceNameIssue nameIssue = InstanceNaming.Validate(name);
        if (nameIssue != InstanceNameIssue.None)
        {
            string? message = InstanceNameText.Describe(_strings, nameIssue);
            return new GameInstallResult(false, message ?? _strings.GetString("Launch_Failed"));
        }

        string? accountName = _settings.SteamAccountName;
        if (string.IsNullOrWhiteSpace(accountName))
        {
            _logger.LogWarning("下载 {Version} 失败：未登录 Steam", version.VersionLabel);
            return new GameInstallResult(false, _strings.GetString("Download_LoginRequired"));
        }

        if (_instances.IsNameTaken(name))
        {
            return new GameInstallResult(
                false,
                _strings.GetString("Install_InstanceNameDuplicate")
            );
        }

        Guid id = Guid.NewGuid();
        string instanceDirectory = _instances.GetInstallDirectory(id);
        string idText = InstanceLayout.FormatId(id);

        _logger.LogInformation(
            "开始下载 {Version} 到实例 {Instance}（账号 {Account}）",
            version.VersionLabel,
            name,
            LogRedaction.MaskAccountName(accountName)
        );

        progress?.Report(
            new DownloadProgressInfo(
                DownloadStage.Preparing,
                0,
                _strings.GetString("Install_CheckingSize")
            )
        );

        string stagingDirectory = Path.Combine(
            _instancesRoot,
            InstanceLayout.StagingDirectoryName,
            idText
        );
        string metadataDirectory = Path.Combine(AppPaths.SddDirectory, idText);

        IProgress<SddProgress> lineProgress = new Progress<SddProgress>(value =>
            progress?.Report(
                new DownloadProgressInfo(
                    DownloadStage.DownloadingGame,
                    Math.Clamp(value.Percent, 0, 100),
                    _strings.Format("Install_DownloadingFormat", value.Percent),
                    value.Total > 0 ? value.Total : null
                )
            )
        );

        IProgress<SddPrepareProgress> stageProgress = new Progress<SddPrepareProgress>(value =>
        {
            string? message = DescribePrepareStep(value);
            if (message is not null)
            {
                progress?.Report(new DownloadProgressInfo(DownloadStage.Preparing, 0, message));
            }
        });

        try
        {
            TryDeleteDirectory(stagingDirectory);
            Directory.CreateDirectory(stagingDirectory);

            SddDownloadResult result = await _sdd.DownloadAsync(
                new SddDownloadRequest(
                    accountName,
                    version.ManifestId,
                    stagingDirectory,
                    metadataDirectory
                ),
                lineProgress,
                stageProgress,
                cancellationToken
            );

            if (!result.IsSuccess)
            {
                return await FailAsync(ComposeFailureText(result));
            }

            string exePath = Path.Combine(stagingDirectory, InstanceLayout.ExecutableName);
            if (!File.Exists(exePath))
            {
                return await FailAsync(_strings.GetString("Install_ExeMissing"));
            }

            DateTimeOffset createdAt = DateTimeOffset.UtcNow;
            Directory.Move(stagingDirectory, instanceDirectory);

            GameInstance ready = new(
                id,
                name,
                instanceDirectory,
                InstanceState.Ready,
                version.ManifestId,
                version.VersionLabel,
                createdAt,
                null
            );
            try
            {
                _instances.Insert(ready);
            }
            catch (Exception ex)
                when (ex is SqliteException or IOException or UnauthorizedAccessException)
            {
                _logger.LogError(ex, "写入实例数据库失败，回滚实例目录");
                TryMoveBackDirectory(instanceDirectory, stagingDirectory);
                string reason = ex is SqliteException { SqliteErrorCode: 19 }
                    ? _strings.GetString("Install_InstanceNameDuplicate")
                    : _strings.GetString("Install_MetadataWriteFailed");
                return await FailAsync(reason);
            }

            progress?.Report(
                new DownloadProgressInfo(
                    DownloadStage.Completed,
                    100,
                    _strings.Format("Install_DownloadingFormat", 100d)
                )
            );
            _logger.LogInformation(
                "下载 {Version} 完成，实例目录 {Directory}",
                version.VersionLabel,
                instanceDirectory
            );

            await Task.Run(
                () => CleanupWorkDirectories(instanceDirectory, metadataDirectory),
                CancellationToken.None
            );
            return new GameInstallResult(
                true,
                _strings.Format("Install_SucceededFormat", version.VersionLabel),
                ready
            );
        }
        catch (OperationCanceledException)
        {
            return await FailAsync(_strings.GetString("Install_Cancelled"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "下载 {Version} 过程中出现异常", version.VersionLabel);
            return await FailAsync(_strings.Format("Download_FailedFormat", ex.Message));
        }

        async Task<GameInstallResult> FailAsync(string message)
        {
            _logger.LogError(
                "下载 {Version} 失败：{Reason}",
                version.VersionLabel,
                LogRedaction.Scrub(message)
            );
            await Task.Run(
                () =>
                {
                    TryDeleteDirectory(stagingDirectory);
                    TryDeleteDirectory(metadataDirectory);
                },
                CancellationToken.None
            );
            progress?.Report(new DownloadProgressInfo(DownloadStage.Failed, 0, message));
            return new GameInstallResult(false, message);
        }
    }

    private void TryMoveBackDirectory(string instanceDirectory, string stagingDirectory)
    {
        try
        {
            if (Directory.Exists(instanceDirectory))
            {
                Directory.Move(instanceDirectory, stagingDirectory);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(ex, "回滚实例目录到暂存目录失败：{Directory}", instanceDirectory);
        }
    }

    private string? DescribePrepareStep(SddPrepareProgress value) =>
        value.Step switch
        {
            "connecting" when value.Attempt is > 0 => _strings.Format(
                "Install_PrepareConnectingRetryFormat",
                value.Attempt.Value
            ),
            "connecting" => _strings.GetString("Install_PrepareConnecting"),
            "app_info" => _strings.GetString("Install_PrepareAppInfo"),
            "server_list" => _strings.GetString("Install_PrepareServerList"),
            "manifest" when value.Attempt is > 1 && value.MaxAttempts is > 0 => _strings.Format(
                "Install_PrepareManifestRetryFormat",
                value.Attempt.Value,
                value.MaxAttempts.Value
            ),
            "manifest" when value.DepotId is not null => _strings.Format(
                "Install_PrepareManifestFormat",
                value.DepotId.Value
            ),
            "processing" when value.DepotId is not null => _strings.Format(
                "Install_PrepareProcessingFormat",
                value.DepotId.Value
            ),
            _ => null,
        };

    private string ComposeFailureText(SddDownloadResult result)
    {
        if (result.ErrorCode is SddErrorCode.AuthRequired or SddErrorCode.AuthFailed)
        {
            return _strings.GetString("Download_LoginRequired");
        }

        if (result.ErrorCode == SddErrorCode.DepotUnavailable)
        {
            return _strings.GetString("Install_DepotUnavailable");
        }

        return string.IsNullOrWhiteSpace(result.ErrorMessage)
            ? _strings.Format("Install_FailedExitCodeFormat", result.ExitCode)
            : _strings.Format("Download_FailedFormat", result.ErrorMessage);
    }

    private static void CleanupWorkDirectories(string instanceDirectory, string metadataDirectory)
    {
        TryDeleteDirectory(Path.Combine(instanceDirectory, ".StarDepotDownloader"));
        TryDeleteDirectory(metadataDirectory);
    }

    private static void TryDeleteDirectory(string directory)
    {
        try
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
