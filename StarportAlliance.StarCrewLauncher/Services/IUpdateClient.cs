namespace StarportAlliance.StarCrewLauncher.Services;

internal interface IUpdateClient
{
    bool IsInstalled { get; }

    string? CurrentVersion { get; }

    Task<string?> CheckForUpdatesAsync(CancellationToken cancellationToken);

    Task OpenInstallerAsync(CancellationToken cancellationToken);
}
