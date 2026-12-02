namespace StarportAlliance.StarCrewLauncher.Features.Download.Models;

internal sealed record VersionCatalog(decimal Version, IReadOnlyList<GameVersionEntry> Versions);

internal sealed record VersionCatalogLoadResult(VersionCatalog Catalog, DateTimeOffset WrittenAt);
