using Microsoft.Extensions.Logging;
using StarportAlliance.StarCrewLauncher.Features.Instances.Models;
using StarportAlliance.StarCrewLauncher.Platform;
using StarportAlliance.StarCrewLauncher.Shared.Services;

namespace StarportAlliance.StarCrewLauncher.Features.Instances;

internal sealed class InstanceLauncher
{
    private const int SteamWaitAttempts = 20;
    private static readonly TimeSpan SteamWaitInterval = TimeSpan.FromMilliseconds(500);

    private readonly InstanceCatalog _instances;
    private readonly AppStrings _strings;
    private readonly ILogger<InstanceLauncher> _logger;

    public InstanceLauncher(
        InstanceCatalog instances,
        AppStrings strings,
        ILogger<InstanceLauncher> logger
    )
    {
        ArgumentNullException.ThrowIfNull(instances);
        ArgumentNullException.ThrowIfNull(strings);
        ArgumentNullException.ThrowIfNull(logger);
        _instances = instances;
        _strings = strings;
        _logger = logger;
    }

    public async Task<LaunchOutcome> LaunchAsync(
        GameInstance instance,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(instance);
        cancellationToken.ThrowIfCancellationRequested();

        if (instance.State != InstanceState.Ready)
        {
            _logger.LogWarning("实例 {Instance} 状态不是就绪，无法启动", instance.Name);
            return new LaunchOutcome(false, _strings.GetString("Launch_NotReady"));
        }

        string exePath = Path.Combine(instance.InstallDirectory, InstanceLayout.ExecutableName);
        if (!File.Exists(exePath))
        {
            _logger.LogWarning("实例 {Instance} 缺少游戏可执行文件 {Path}", instance.Name, exePath);
            return new LaunchOutcome(false, _strings.GetString("Launch_GameFileMissing"));
        }

        await EnsureSteamOnlineAsync(_logger, cancellationToken);

        try
        {
            if (ProcessStarter.TryStart(exePath, instance.InstallDirectory, out string? error))
            {
                _instances.UpdateLastLaunched(instance, DateTimeOffset.UtcNow);
                _logger.LogInformation("实例 {Instance} 启动成功", instance.Name);
                return new LaunchOutcome(true, _strings.GetString("Launch_Started"));
            }

            _logger.LogError("实例 {Instance} 启动失败：{Error}", instance.Name, error);
            return new LaunchOutcome(false, error ?? _strings.GetString("Launch_Failed"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "实例 {Instance} 启动异常", instance.Name);
            return new LaunchOutcome(false, ex.Message);
        }
    }

    private static async Task EnsureSteamOnlineAsync(
        ILogger<InstanceLauncher> logger,
        CancellationToken cancellationToken
    )
    {
        if (WindowsSteamClient.IsSteamRunning())
        {
            return;
        }

        logger.LogDebug("Steam 未运行，尝试拉起");
        if (!WindowsSteamClient.TryStartSteam())
        {
            logger.LogDebug("Steam 拉起失败");
            return;
        }

        for (
            int attempt = 0;
            attempt < SteamWaitAttempts && !WindowsSteamClient.IsSteamRunning();
            attempt++
        )
        {
            await Task.Delay(SteamWaitInterval, cancellationToken);
        }
    }
}
