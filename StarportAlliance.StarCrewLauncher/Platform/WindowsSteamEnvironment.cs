using Microsoft.Win32;

namespace StarportAlliance.StarCrewLauncher.Platform;

internal static class WindowsSteamEnvironment
{
    public static IEnumerable<string?> GetRegistrySteamPaths()
    {
        yield return ReadRegistrySteamPath(RegistryHive.CurrentUser, @"Software\Valve\Steam");
        yield return ReadRegistrySteamPath(RegistryHive.LocalMachine, @"SOFTWARE\Valve\Steam");
        yield return ReadRegistrySteamPath(
            RegistryHive.LocalMachine,
            @"SOFTWARE\WOW6432Node\Valve\Steam"
        );
    }

    public static bool DirectoryExists(string path) => Directory.Exists(path);

    public static bool FileExists(string path) => File.Exists(path);

    public static string GetProgramFilesX86() =>
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

    public static string GetProgramFiles() =>
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);

    private static string? ReadRegistrySteamPath(RegistryHive hive, string subKey)
    {
        try
        {
            using RegistryKey? baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Default);
            using RegistryKey? key = baseKey.OpenSubKey(subKey);
            string? raw = key?.GetValue("SteamPath") as string;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            return raw.Replace('/', Path.DirectorySeparatorChar);
        }
        catch
        {
            return null;
        }
    }
}
