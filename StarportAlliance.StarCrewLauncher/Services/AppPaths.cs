using Microsoft.Windows.Storage;

namespace StarportAlliance.StarCrewLauncher.Services;

internal static class AppPaths
{
    private static readonly ApplicationData Default = ApplicationData.GetDefault();

    public static string DataDirectory { get; } =
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "StarportAlliance",
            "StarCrewLauncher"
        );

    public static string InstancesDirectory { get; } = Path.Combine(DataDirectory, "Instances");

    public static string LocalStateDirectory { get; } = Default.LocalPath;

    public static string SettingsFile { get; } = Path.Combine(DataDirectory, "settings.json");

    public static string CacheDirectory { get; } = Path.Combine(DataDirectory, "cache");

    public static string BackgroundDirectory { get; } = Path.Combine(DataDirectory, "Background");

    public static string LogDirectory { get; } = Path.Combine(LocalStateDirectory, "Logs");

    public static string SddDirectory { get; } = Path.Combine(DataDirectory, "Sdd");

    public static string SddAccountFile { get; } = Path.Combine(SddDirectory, "account.config");
}
