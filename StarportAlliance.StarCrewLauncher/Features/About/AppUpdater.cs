using Microsoft.Extensions.Logging;
using StarportAlliance.StarCrewLauncher.Features.About.Models;
using StarportAlliance.StarCrewLauncher.Shared.Services;

namespace StarportAlliance.StarCrewLauncher.Features.About;

internal sealed class AppUpdater
{
    private readonly AppInstallerUpdateClient _client;
    private readonly AppStrings _strings;
    private readonly ILogger<AppUpdater> _logger;

    public AppUpdater(
        AppInstallerUpdateClient client,
        AppStrings strings,
        ILogger<AppUpdater> logger
    )
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(strings);
        ArgumentNullException.ThrowIfNull(logger);
        _client = client;
        _strings = strings;
        _logger = logger;
    }

    public async Task<UpdateCheckResult> CheckOnlyAsync(
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            string? version = await _client
                .CheckForUpdatesAsync(cancellationToken)
                .ConfigureAwait(false);
            if (version is null)
            {
                string current = AppInstallerUpdateClient.CurrentVersion;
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
