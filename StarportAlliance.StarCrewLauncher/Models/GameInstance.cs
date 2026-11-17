namespace StarportAlliance.StarCrewLauncher.Models;

internal sealed record GameInstance(
    string Name,
    string InstallDirectory,
    InstanceState State,
    long? ManifestId,
    string? GameVersionLabel,
    DateTimeOffset? CreatedAt,
    DateTimeOffset? LastLaunchedAt
);
