using StarportAlliance.StarCrewLauncher;

namespace StarportAlliance.StarCrewLauncher.Platform;

internal static class AppInfo
{
    public static string Version
    {
        get
        {
            Version version = typeof(App).Assembly.GetName().Version ?? new(0, 0, 0, 0);
            return $"{version.Major}.{version.Minor}.{version.Build}.{Math.Max(version.Revision, 0)}";
        }
    }
}
