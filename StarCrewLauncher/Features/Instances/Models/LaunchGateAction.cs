namespace StarCrewLauncher.Features.Instances.Models;

internal enum LaunchGateAction
{
    Cancelled,
    WaitForSteamProcess,
    FailSteamExited,
    WaitForSteamOnline,
    RunSteamProbe,
    LaunchGame,
}
