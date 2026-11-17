namespace StarportAlliance.StarCrewLauncher.Services;

internal interface IUpdateClient
{
    string CurrentVersion { get; }

    Task<string?> CheckForUpdatesAsync(CancellationToken cancellationToken);

    Task OpenInstallerAsync(CancellationToken cancellationToken);
}
