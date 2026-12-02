using System.Diagnostics;

namespace StarportAlliance.StarCrewLauncher.Platform;

internal static class WindowsSteamClient
{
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

    public static bool TryStartSteam()
    {
        string? exePath = FindSteamExe();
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

    private static string? FindSteamExe()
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
}
