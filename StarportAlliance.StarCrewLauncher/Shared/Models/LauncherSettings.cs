namespace StarportAlliance.StarCrewLauncher.Shared.Models;

internal sealed record LauncherSettings(
    int Version,
    string? SteamAccountName,
    string? LastInstanceName
)
{
    public static LauncherSettings Empty { get; } = new(1, null, null);
}
