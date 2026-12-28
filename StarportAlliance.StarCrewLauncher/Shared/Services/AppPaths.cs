using Microsoft.Windows.Storage;

namespace StarportAlliance.StarCrewLauncher.Shared.Services;

internal static class AppPaths
{
    private static readonly ApplicationData Default = ApplicationData.GetDefault();

    public static string LocalStateDirectory { get; } = Default.LocalPath;

    public static string InstancesDirectory { get; } =
        Path.Combine(LocalStateDirectory, "Instances");

    public static string InstancesDatabaseFile { get; } =
        Path.Combine(LocalStateDirectory, "Instances.db");

    public static string LocalCacheDirectory { get; } = Default.LocalCachePath;

    public static string CacheDirectory { get; } = Path.Combine(LocalCacheDirectory, "Catalog");

    public static string BackgroundDirectory { get; } =
        Path.Combine(LocalStateDirectory, "Background");

    public static string LogDirectory { get; } = Path.Combine(LocalStateDirectory, "Logs");

    public static string SddDirectory { get; } =
        Path.Combine(LocalStateDirectory, "StarDepotDownloader");

    public static string SddAccountFile { get; } = Path.Combine(SddDirectory, "Account.config");
}
