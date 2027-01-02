namespace StarCrewLauncher.Features.Instances.Models;

internal readonly record struct LaunchGateSnapshot(
    bool IsCancelled,
    bool SteamRunning,
    bool ActiveSteamProcess,
    bool HasActiveUser,
    SteamConnectionState LogState,
    bool SteamWorksReady,
    double SecondsSinceSteamMissing
);
