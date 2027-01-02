using System.Diagnostics;
using System.Text;
using Microsoft.Win32;
using StarCrewLauncher.Platform.Models;

namespace StarCrewLauncher.Platform;

internal static class WindowsSteamClient
{
    private const string ActiveProcessRegistryPath = @"Software\Valve\Steam\ActiveProcess";
    private const int LogTailBytes = 256 * 1024;

    public static bool IsSteamRunning()
    {
        Process[] processes = Process.GetProcessesByName("steam");
        try
        {
            return processes.Length > 0;
        }
        finally
        {
            foreach (Process process in processes)
            {
                process.Dispose();
            }
        }
    }

    public static SteamProcessSnapshot GetProcessSnapshot()
    {
        Process[] processes = Process.GetProcessesByName("steam");
        HashSet<int> pids = [];
        try
        {
            foreach (Process process in processes)
            {
                pids.Add(process.Id);
            }
        }
        finally
        {
            foreach (Process process in processes)
            {
                process.Dispose();
            }
        }

        int? activePid = null;
        bool hasActiveUser = false;
        try
        {
            using RegistryKey? baseKey = RegistryKey.OpenBaseKey(
                RegistryHive.CurrentUser,
                RegistryView.Default
            );
            using RegistryKey? key = baseKey.OpenSubKey(ActiveProcessRegistryPath);
            if (key?.GetValue("pid") is int pid)
            {
                activePid = pid;
            }

            hasActiveUser = IsNonZero(key?.GetValue("ActiveUser"));
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (System.Security.SecurityException) { }

        bool activeSteamProcess = activePid is > 0 && pids.Contains(activePid.Value);
        return new SteamProcessSnapshot(
            pids.Count > 0,
            activeSteamProcess,
            hasActiveUser,
            activePid
        );
    }

    public static bool TryStartSteam()
    {
        string? exePath = FindSteamExecutable();
        if (string.IsNullOrEmpty(exePath))
        {
            return false;
        }

        return ProcessStarter.TryStart(
            exePath,
            Path.GetDirectoryName(exePath) ?? string.Empty,
            out _
        );
    }

    public static string? FindSteamExecutable()
    {
        List<string?> candidates = [.. WindowsSteamEnvironment.GetRegistrySteamPaths()];
        candidates.Add(Path.Combine(WindowsSteamEnvironment.GetProgramFilesX86(), "Steam"));
        candidates.Add(Path.Combine(WindowsSteamEnvironment.GetProgramFiles(), "Steam"));

        foreach (string? dir in candidates)
        {
            if (!string.IsNullOrWhiteSpace(dir) && WindowsSteamEnvironment.DirectoryExists(dir))
            {
                string candidate = Path.Combine(dir, "steam.exe");
                if (WindowsSteamEnvironment.FileExists(candidate))
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    public static string? ReadConnectionLogTail()
    {
        string? steamExe = FindSteamExecutable();
        string? steamDirectory = steamExe is null ? null : Path.GetDirectoryName(steamExe);
        if (string.IsNullOrEmpty(steamDirectory))
        {
            return null;
        }

        string logPath = Path.Combine(steamDirectory, "logs", "connection_log.txt");
        try
        {
            using FileStream stream = new(
                logPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite | FileShare.Delete
            );
            long length = stream.Length;
            long startOffset = Math.Max(0L, length - LogTailBytes);
            stream.Seek(startOffset, SeekOrigin.Begin);

            byte[] buffer = new byte[(int)(length - startOffset)];
            int total = 0;
            while (total < buffer.Length)
            {
                int read = stream.Read(buffer, total, buffer.Length - total);
                if (read == 0)
                {
                    break;
                }

                total += read;
            }

            string text = Encoding.UTF8.GetString(buffer, 0, total);
            if (startOffset == 0)
            {
                return text;
            }

            int firstNewLine = text.IndexOf('\n', StringComparison.Ordinal);
            return firstNewLine >= 0 ? text[(firstNewLine + 1)..] : string.Empty;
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

    private static bool IsNonZero(object? value) =>
        value switch
        {
            int number => number != 0,
            long number => number != 0,
            uint number => number != 0,
            ulong number => number != 0,
            _ => false,
        };
}
