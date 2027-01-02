namespace StarCrewLauncher.Features.Instances.Models;

internal enum LaunchFailureKind
{
    None,
    NotReady,
    GameFileMissing,
    SteamNotFound,
    SteamStartFailed,
    SteamExited,
    ProbeFailed,
    GameStartFailed,
    GameExitedEarly,
}
