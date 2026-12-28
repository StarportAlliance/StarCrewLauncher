namespace StarportAlliance.StarCrewLauncher.Features.Instances.Models;

internal sealed record GameInstance(
    Guid Id,
    string Name,
    string InstallDirectory,
    InstanceState State,
    long? ManifestId,
    string? GameVersionLabel,
    DateTimeOffset? CreatedAt,
    DateTimeOffset? LastLaunchedAt,
    bool IsFavorite = false
);
