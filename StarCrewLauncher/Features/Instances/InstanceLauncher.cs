using System.Diagnostics;
using Microsoft.Extensions.Logging;
using StarCrewLauncher.Features.Instances.Models;
using StarCrewLauncher.Platform;
using StarCrewLauncher.Platform.Models;
using StarCrewLauncher.Shared.Services;

namespace StarCrewLauncher.Features.Instances;

internal sealed class InstanceLauncher(
    InstanceCatalog instances,
    SteamReadyProbeRunner probeRunner,
    AppStrings strings,
    ILogger<InstanceLauncher> logger
)
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan SurvivalPollInterval = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan ProbeRetryInterval = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan ManualLoginHintDelay = TimeSpan.FromSeconds(5);

    public async Task<LaunchOutcome> LaunchAsync(
        GameInstance instance,
        IProgress<LaunchProgressInfo>? progress = null,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(instance);

        try
        {
            Report(progress, LaunchStage.CheckingFiles, strings.GetString("Launch_StepChecking"));
            if (instance.State != InstanceState.Ready)
            {
                logger.LogWarning("实例 {Instance} 状态不是就绪，无法启动", instance.Name);
                return Failure(LaunchFailureKind.NotReady, "Launch_NotReady");
            }

            string exePath = Path.Combine(instance.InstallDirectory, InstanceLayout.ExecutableName);
            string steamApiPath = Path.Combine(
                instance.InstallDirectory,
                SteamReadyProbe.SteamApiRelativePath
            );
            if (!File.Exists(exePath))
            {
                logger.LogWarning(
                    "实例 {Instance} 缺少游戏可执行文件 {Path}",
                    instance.Name,
                    exePath
                );
                return Failure(LaunchFailureKind.GameFileMissing, "Launch_GameFileMissing");
            }

            if (!File.Exists(steamApiPath))
            {
                logger.LogWarning(
                    "实例 {Instance} 缺少 Steamworks DLL {Path}",
                    instance.Name,
                    steamApiPath
                );
                return Failure(LaunchFailureKind.GameFileMissing, "Launch_SteamWorksMissing");
            }

            Report(
                progress,
                LaunchStage.PreparingSteam,
                strings.GetString("Launch_StepCheckingSteam")
            );
            if (!WindowsSteamClient.IsSteamRunning())
            {
                if (WindowsSteamClient.FindSteamExecutable() is null)
                {
                    logger.LogWarning("未找到 Steam 可执行文件，取消启动");
                    return Failure(LaunchFailureKind.SteamNotFound, "Launch_SteamNotFound");
                }

                Report(
                    progress,
                    LaunchStage.PreparingSteam,
                    strings.GetString("Launch_SteamStarting")
                );
                if (!WindowsSteamClient.TryStartSteam())
                {
                    logger.LogWarning("拉起 Steam 客户端失败");
                    return Failure(LaunchFailureKind.SteamStartFailed, "Launch_SteamStartFailed");
                }
            }

            DateTimeOffset steamStartDeadline =
                DateTimeOffset.UtcNow
                + TimeSpan.FromSeconds(LaunchGateRules.SteamMissingGraceSeconds);
            while (!WindowsSteamClient.IsSteamRunning())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (DateTimeOffset.UtcNow >= steamStartDeadline)
                {
                    logger.LogWarning("拉起 Steam 后进程未在宽限期内出现");
                    return Failure(LaunchFailureKind.SteamStartFailed, "Launch_SteamStartTimeout");
                }

                await Task.Delay(PollInterval, cancellationToken);
            }

            LaunchOutcome steamOutcome = await WaitForSteamOnlineAsync(
                instance,
                progress,
                cancellationToken
            );
            if (!steamOutcome.IsSuccess)
            {
                return steamOutcome;
            }

            return await LaunchAndConfirmGameAsync(instance, exePath, progress, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation("用户取消启动实例 {Instance}", instance.Name);
            return new LaunchOutcome(
                false,
                strings.GetString("Launch_Cancelled"),
                IsCancelled: true
            );
        }
    }

    private async Task<LaunchOutcome> WaitForSteamOnlineAsync(
        GameInstance instance,
        IProgress<LaunchProgressInfo>? progress,
        CancellationToken cancellationToken
    )
    {
        Report(
            progress,
            LaunchStage.WaitingSteamOnline,
            strings.GetString("Launch_WaitSteamOnline")
        );

        DateTimeOffset stageStartedAt = DateTimeOffset.UtcNow;
        DateTimeOffset? missingSince = null;
        DateTimeOffset nextProbeAt = DateTimeOffset.MinValue;
        bool steamWorksReady = false;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            SteamProcessSnapshot steamSnapshot = WindowsSteamClient.GetProcessSnapshot();
            double missingSeconds = 0;
            if (!steamSnapshot.SteamRunning)
            {
                missingSince ??= DateTimeOffset.UtcNow;
                missingSeconds = (DateTimeOffset.UtcNow - missingSince.Value).TotalSeconds;
            }
            else
            {
                missingSince = null;
            }

            string? logTail = steamSnapshot.ActiveSteamProcess
                ? WindowsSteamClient.ReadConnectionLogTail()
                : null;
            SteamConnectionState logState = logTail is null
                ? SteamConnectionState.Unknown
                : SteamConnectionLogParser.Parse(logTail);

            bool preconditionsReady =
                steamSnapshot.SteamRunning
                && steamSnapshot.ActiveSteamProcess
                && steamSnapshot.HasActiveUser
                && logState == SteamConnectionState.LoggedOn;
            if (!preconditionsReady)
            {
                steamWorksReady = false;
            }

            LaunchGateAction action = LaunchGateRules.Evaluate(
                new LaunchGateSnapshot(
                    cancellationToken.IsCancellationRequested,
                    steamSnapshot.SteamRunning,
                    steamSnapshot.ActiveSteamProcess,
                    steamSnapshot.HasActiveUser,
                    logState,
                    steamWorksReady,
                    missingSeconds
                )
            );

            switch (action)
            {
                case LaunchGateAction.Cancelled:
                    throw new OperationCanceledException(cancellationToken);

                case LaunchGateAction.WaitForSteamProcess:
                    int remainingSeconds = (int)
                        Math.Ceiling(
                            Math.Max(0, LaunchGateRules.SteamMissingGraceSeconds - missingSeconds)
                        );
                    Report(
                        progress,
                        LaunchStage.WaitingSteamOnline,
                        strings.Format("Launch_SteamRecoveringFormat", remainingSeconds)
                    );
                    await Task.Delay(PollInterval, cancellationToken);
                    continue;

                case LaunchGateAction.FailSteamExited:
                    logger.LogWarning(
                        "等待 Steam 登录期间进程持续消失超过 {Seconds} 秒",
                        LaunchGateRules.SteamMissingGraceSeconds
                    );
                    return Failure(LaunchFailureKind.SteamExited, "Launch_SteamExited");

                case LaunchGateAction.WaitForSteamOnline:
                    Report(
                        progress,
                        LaunchStage.WaitingSteamOnline,
                        ResolveSteamOnlineWaitMessage(
                            logState,
                            DateTimeOffset.UtcNow - stageStartedAt
                        )
                    );
                    await Task.Delay(PollInterval, cancellationToken);
                    continue;

                case LaunchGateAction.RunSteamProbe:
                    if (DateTimeOffset.UtcNow < nextProbeAt)
                    {
                        TimeSpan remaining = nextProbeAt - DateTimeOffset.UtcNow;
                        TimeSpan delay =
                            remaining < TimeSpan.Zero ? TimeSpan.Zero
                            : remaining < PollInterval ? remaining
                            : PollInterval;
                        await Task.Delay(delay, cancellationToken);
                        continue;
                    }

                    Report(
                        progress,
                        LaunchStage.WaitingSteamOnline,
                        strings.GetString("Launch_VerifySteamWorks")
                    );
                    SteamProbeResult probeResult = await probeRunner.RunAsync(
                        instance.InstallDirectory,
                        cancellationToken
                    );
                    if (probeResult == SteamProbeResult.InfrastructureFailure)
                    {
                        logger.LogError("Steamworks 终检组件异常，终止本次启动");
                        return Failure(LaunchFailureKind.ProbeFailed, "Launch_ProbeFailed");
                    }

                    steamWorksReady = probeResult == SteamProbeResult.Ready;
                    if (!steamWorksReady)
                    {
                        nextProbeAt = DateTimeOffset.UtcNow + ProbeRetryInterval;
                    }

                    continue;

                case LaunchGateAction.LaunchGame:
                    return new LaunchOutcome(true, strings.GetString("Launch_Started"));

                default:
                    throw new InvalidOperationException("未知的启动门控动作");
            }
        }
    }

    private async Task<LaunchOutcome> LaunchAndConfirmGameAsync(
        GameInstance instance,
        string exePath,
        IProgress<LaunchProgressInfo>? progress,
        CancellationToken cancellationToken
    )
    {
        Report(
            progress,
            LaunchStage.LaunchingGame,
            strings.GetString("Launch_LaunchingGame"),
            canCancel: false
        );

        cancellationToken.ThrowIfCancellationRequested();

        if (
            !ProcessStarter.TryStartProcess(
                exePath,
                instance.InstallDirectory,
                out Process? gameProcess,
                out string? error
            ) || gameProcess is null
        )
        {
            logger.LogError("实例 {Instance} 启动失败：{Error}", instance.Name, error);
            return Failure(LaunchFailureKind.GameStartFailed, "Launch_ProcessStartFailed");
        }

        using (gameProcess)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            while (true)
            {
                GameSurvivalAction survival = LaunchGateRules.EvaluateGameSurvival(
                    gameProcess.HasExited,
                    stopwatch.Elapsed.TotalSeconds
                );
                if (survival == GameSurvivalAction.FailedExited)
                {
                    int? exitCode = TryGetExitCode(gameProcess);
                    logger.LogError(
                        "实例 {Instance} 启动后立即退出，退出代码 {ExitCode}",
                        instance.Name,
                        exitCode
                    );
                    string message = exitCode is int code
                        ? strings.Format("Launch_GameExitedEarlyFormat", code)
                        : strings.GetString("Launch_GameExitedEarly");
                    return new LaunchOutcome(false, message, LaunchFailureKind.GameExitedEarly);
                }

                if (survival == GameSurvivalAction.Succeeded)
                {
                    instances.UpdateLastLaunched(instance, DateTimeOffset.UtcNow);
                    logger.LogInformation("实例 {Instance} 启动成功", instance.Name);
                    return new LaunchOutcome(true, strings.GetString("Launch_Started"));
                }

                await Task.Delay(SurvivalPollInterval, CancellationToken.None);
            }
        }
    }

    private string ResolveSteamOnlineWaitMessage(SteamConnectionState logState, TimeSpan elapsed) =>
        logState switch
        {
            SteamConnectionState.Connecting or SteamConnectionState.LoggingOn => strings.GetString(
                "Launch_SteamConnecting"
            ),
            SteamConnectionState.LoggedOff
            or SteamConnectionState.Unknown when elapsed >= ManualLoginHintDelay =>
                strings.GetString("Launch_WaitSteamManualLogin"),
            _ => strings.GetString("Launch_WaitSteamOnline"),
        };

    private static int? TryGetExitCode(Process process)
    {
        try
        {
            return process.ExitCode;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private LaunchOutcome Failure(LaunchFailureKind kind, string resourceKey) =>
        new(false, strings.GetString(resourceKey), kind);

    private static void Report(
        IProgress<LaunchProgressInfo>? progress,
        LaunchStage stage,
        string message,
        bool canCancel = true
    ) => progress?.Report(new LaunchProgressInfo(stage, message, canCancel));
}
