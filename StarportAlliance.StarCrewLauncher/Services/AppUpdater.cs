using Microsoft.Extensions.Logging;
using StarportAlliance.StarCrewLauncher.Models;

namespace StarportAlliance.StarCrewLauncher.Services;

internal sealed class AppUpdater
{
    private readonly IUpdateClient _client;
    private readonly IAppStrings _strings;
    private readonly ILogger<AppUpdater> _logger;

    public AppUpdater(IUpdateClient client, IAppStrings strings, ILogger<AppUpdater> logger)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(strings);
        ArgumentNullException.ThrowIfNull(logger);
        _client = client;
        _strings = strings;
        _logger = logger;
    }

    public string? CurrentVersion => _client.CurrentVersion;

    public async Task<UpdateCheckResult> CheckOnlyAsync(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_client.IsInstalled)
        {
            _logger.LogInformation("更新检查跳过：当前不是安装版");
            return new UpdateCheckResult(
                UpdateState.NotInstalled,
                null,
                _strings.GetString("Update_DevRunSkip")
            );
        }

        try
        {
            string? version = await _client
                .CheckForUpdatesAsync(cancellationToken)
                .ConfigureAwait(false);
            if (version is null)
            {
                string current =
                    _client.CurrentVersion ?? _strings.GetString("Update_UnknownVersion");
                _logger.LogInformation("更新检查完成：已是最新 {Version}", current);
                return new UpdateCheckResult(
                    UpdateState.UpToDate,
                    null,
                    _strings.Format("Update_UpToDateFormat", current)
                );
            }

            _logger.LogInformation("更新检查完成：发现新版本 {Version}", version);
            return new UpdateCheckResult(UpdateState.Available, version, string.Empty);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "更新检查失败");
            return new UpdateCheckResult(
                UpdateState.Failed,
                null,
                _strings.Format("Update_CheckFailedFormat", ex.Message)
            );
        }
    }

    public async Task<UpdateCheckResult> OpenInstallerAsync(
        string version,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(version);
        cancellationToken.ThrowIfCancellationRequested();

        if (!_client.IsInstalled)
        {
            _logger.LogInformation("更新安装跳过：当前不是安装版");
            return new UpdateCheckResult(
                UpdateState.NotInstalled,
                null,
                _strings.GetString("Update_DevRunSkip")
            );
        }

        try
        {
            _logger.LogInformation("打开系统安装程序更新到 {Version}", version);
            await _client.OpenInstallerAsync(cancellationToken).ConfigureAwait(false);
            return new UpdateCheckResult(UpdateState.Available, version, string.Empty);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "打开系统安装程序失败");
            return new UpdateCheckResult(
                UpdateState.Failed,
                null,
                _strings.Format("Update_OpenInstallerFailedFormat", ex.Message)
            );
        }
    }
}
