namespace StarportAlliance.StarCrewLauncher.Features.Download.Models;

internal sealed record SddDepot(uint DepotId, ulong ManifestId);

internal sealed record SddStartInfo(IReadOnlyList<SddDepot> Depots, long TotalBytes);

internal sealed record SddProgress(long Downloaded, long Total, double Percent);

internal sealed record SddPrepareProgress(
    string Step,
    uint? DepotId,
    int? Attempt,
    int? MaxAttempts
);

internal sealed record SddQrCode(int Size, IReadOnlyList<string> Rows);

internal sealed record SddAuthStatus(bool Checked, bool HasCredentials, string? AccountName);

internal sealed record SddDownloadRequest(
    string AccountName,
    long ManifestId,
    string InstanceDirectory,
    string MetadataDirectory
);

internal sealed record SddLoginResult(
    bool IsSuccess,
    string? AccountName,
    string? ErrorCode,
    string? ErrorMessage
);

internal sealed record SddDownloadResult(
    bool IsSuccess,
    long? TotalBytes,
    int ExitCode,
    string? ErrorCode,
    string? ErrorMessage
);

internal sealed record SddLogoutResult(bool IsSuccess, string? ErrorCode, string? ErrorMessage);

internal static class SddErrorCode
{
    public const string AuthRequired = "auth_required";

    public const string AuthFailed = "auth_failed";
    public const string DepotUnavailable = "depot_unavailable";
}
