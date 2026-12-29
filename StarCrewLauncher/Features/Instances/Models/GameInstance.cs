namespace StarCrewLauncher.Features.Instances.Models;

internal sealed record GameInstance(
    Guid Id,
    string Name,
    string InstallDirectory,
    InstanceState State,
    long? ManifestId,
    string? GameVersionLabel,
    DateTimeOffset? CreatedAt,
    DateTimeOffset? LastLaunchedAt,
    IReadOnlyList<string> CustomTags,
    bool IsFavorite = false
);
