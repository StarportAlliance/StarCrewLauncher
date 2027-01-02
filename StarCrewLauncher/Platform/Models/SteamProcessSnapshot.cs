namespace StarCrewLauncher.Platform.Models;

internal readonly record struct SteamProcessSnapshot(
    bool SteamRunning,
    bool ActiveSteamProcess,
    bool HasActiveUser,
    int? ActivePid
);
