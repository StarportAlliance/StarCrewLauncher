using System.Diagnostics;

namespace StarCrewLauncher.Platform;

internal static class ProcessStarter
{
    public static bool TryStart(string fileName, string workingDirectory, out string? error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(workingDirectory);
        error = null;

        try
        {
            ProcessStartInfo startInfo = new()
            {
                FileName = fileName,
                WorkingDirectory = workingDirectory,
                UseShellExecute = true,
            };
            Process.Start(startInfo);
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    public static bool TryStartProcess(
        string fileName,
        string workingDirectory,
        out Process? process,
        out string? error
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(workingDirectory);
        process = null;
        error = null;

        try
        {
            ProcessStartInfo startInfo = new()
            {
                FileName = fileName,
                WorkingDirectory = workingDirectory,
                UseShellExecute = true,
            };
            process = Process.Start(startInfo);
            if (process is not null)
            {
                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }
}
