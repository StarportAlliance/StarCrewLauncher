namespace StarportAlliance.StarCrewLauncher.Models;

internal sealed record GameInstallResult(
    bool IsSuccess,
    string Message,
    GameInstance? Instance = null
);
