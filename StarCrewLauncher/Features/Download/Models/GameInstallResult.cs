using StarCrewLauncher.Features.Instances.Models;

namespace StarCrewLauncher.Features.Download.Models;

internal sealed record GameInstallResult(
    bool IsSuccess,
    string Message,
    GameInstance? Instance = null
);
