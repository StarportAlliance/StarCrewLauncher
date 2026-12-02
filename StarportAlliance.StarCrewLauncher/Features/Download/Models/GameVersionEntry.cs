namespace StarportAlliance.StarCrewLauncher.Features.Download.Models;

internal sealed record GameVersionEntry(
    string VersionLabel,
    long ManifestId,
    DateTimeOffset PublishedAt,
    IReadOnlyList<string> Tags,
    long? SizeBytes = null
);
