namespace StarportAlliance.StarCrewLauncher.Models;

internal sealed record DownloadProgressInfo(
    DownloadStage Stage,
    double Percent,
    string Message,
    long? TotalBytes = null
);
