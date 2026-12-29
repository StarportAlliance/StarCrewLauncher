namespace StarCrewLauncher.Features.Download.Models;

internal sealed record DownloadProgressInfo(
    DownloadStage Stage,
    double Percent,
    string Message,
    long? TotalBytes = null
);
