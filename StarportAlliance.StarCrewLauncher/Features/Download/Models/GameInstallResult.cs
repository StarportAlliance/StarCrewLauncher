using StarportAlliance.StarCrewLauncher.Features.Instances.Models;

namespace StarportAlliance.StarCrewLauncher.Features.Download.Models;

internal sealed record GameInstallResult(
    bool IsSuccess,
    string Message,
    GameInstance? Instance = null
);
