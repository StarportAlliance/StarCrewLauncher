using StarportAlliance.StarCrewLauncher.Models;

namespace StarportAlliance.StarCrewLauncher.Services;

internal interface IGameVersionCatalog
{
    Task<VersionCatalogLoadResult> LoadAsync(
        bool forceRefresh = false,
        CancellationToken cancellationToken = default
    );

    void ClearCache();
}
