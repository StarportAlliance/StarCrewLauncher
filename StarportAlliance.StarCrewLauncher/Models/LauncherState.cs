namespace StarportAlliance.StarCrewLauncher.Models;

internal sealed record LauncherState(
    int Version,
    Guid? LastInstanceId,
    string? SteamAccountName,
    IReadOnlyList<GameInstance> Instances
)
{
    public static LauncherState Empty { get; } = new(1, null, null, []);
}
