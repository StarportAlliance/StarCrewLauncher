namespace StarportAlliance.StarCrewLauncher.Models;

internal sealed record GameInstance(
    Guid Id,
    string Name,
    string InstallDirectory,
    int AppId,
    int DepotId,
    long ManifestId,
    string GameVersionLabel,
    InstanceState State,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastLaunchedAt
);
