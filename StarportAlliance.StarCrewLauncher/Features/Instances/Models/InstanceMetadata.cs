namespace StarportAlliance.StarCrewLauncher.Features.Instances.Models;

internal sealed record InstanceMetadata(
    int Version,
    long ManifestId,
    string GameVersionLabel,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastLaunchedAt
)
{
    public const int CurrentVersion = 1;
}
