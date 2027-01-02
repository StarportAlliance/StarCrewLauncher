using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using StarCrewLauncher.Platform.Models;

namespace StarCrewLauncher.Platform;

internal sealed class SteamReadyProbeRunner(ILogger<SteamReadyProbeRunner> logger)
{
    private static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(8);

    public async Task<SteamProbeResult> RunAsync(
        string instanceDirectory,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(instanceDirectory);
        string? processPath = Environment.ProcessPath;
        if (string.IsNullOrEmpty(processPath))
        {
            logger.LogError("无法获取启动器自身路径，Steamworks 终检无法执行");
            return SteamProbeResult.InfrastructureFailure;
        }

        ProcessStartInfo startInfo = new()
        {
            FileName = processPath,
            WorkingDirectory = instanceDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        startInfo.ArgumentList.Add(SteamReadyProbe.ArgumentName);
        startInfo.ArgumentList.Add(instanceDirectory);

        Process? process;
        try
        {
            process = Process.Start(startInfo);
        }
        catch (Win32Exception ex)
        {
            logger.LogError(ex, "启动 Steamworks 终检子进程失败");
            return SteamProbeResult.InfrastructureFailure;
        }
        catch (InvalidOperationException ex)
        {
            logger.LogError(ex, "启动 Steamworks 终检子进程异常");
            return SteamProbeResult.InfrastructureFailure;
        }

        if (process is null)
        {
            return SteamProbeResult.InfrastructureFailure;
        }

        using (process)
        {
            using CancellationTokenSource timeoutCts = new(ProbeTimeout);
            using CancellationTokenSource linkedCts =
                CancellationTokenSource.CreateLinkedTokenSource(
                    cancellationToken,
                    timeoutCts.Token
                );
            try
            {
                await process.WaitForExitAsync(linkedCts.Token);
            }
            catch (OperationCanceledException)
            {
                KillProcessQuietly(process);
                if (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }

                logger.LogWarning("Steamworks 终检子进程超时，已终止并稍后重试");
                return SteamProbeResult.NotReady;
            }

            if (process.ExitCode == SteamReadyProbe.ReadyExitCode)
            {
                return SteamProbeResult.Ready;
            }

            if (process.ExitCode == SteamReadyProbe.NotReadyExitCode)
            {
                return SteamProbeResult.NotReady;
            }

            logger.LogWarning(
                "Steamworks 终检子进程异常退出，退出代码 {ExitCode}",
                process.ExitCode
            );
            return SteamProbeResult.InfrastructureFailure;
        }
    }

    private static void KillProcessQuietly(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (InvalidOperationException) { }
        catch (Win32Exception) { }
    }
}
