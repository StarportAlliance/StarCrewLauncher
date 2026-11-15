namespace StarportAlliance.StarCrewLauncher.Services;

internal static class AppPaths
{
    public static string DataDirectory { get; } =
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "StarportAlliance",
            "StarCrewLauncher"
        );

    public static string InstancesDirectory { get; } = Path.Combine(DataDirectory, "Instances");

    public static string StateFile { get; } = Path.Combine(DataDirectory, "instances.json");

    public static string CacheDirectory { get; } = Path.Combine(DataDirectory, "cache");

    public static string BackgroundDirectory { get; } = Path.Combine(DataDirectory, "Background");

    public static string LogDirectory { get; } = Path.Combine(DataDirectory, "Logs");

    public static string SddDirectory { get; } = Path.Combine(DataDirectory, "Sdd");

    public static string SddAccountFile { get; } = Path.Combine(SddDirectory, "account.config");
}
