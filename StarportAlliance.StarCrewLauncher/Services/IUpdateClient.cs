namespace StarportAlliance.StarCrewLauncher.Services;

internal interface IUpdateClient
{
    bool IsInstalled { get; }

    string? CurrentVersion { get; }

    Task<string?> CheckForUpdatesAsync(CancellationToken cancellationToken);

    Task DownloadUpdatesAsync(
        string version,
        IProgress<int>? progress,
        CancellationToken cancellationToken
    );

    void PrepareUpdateForRestart(string version);
}
