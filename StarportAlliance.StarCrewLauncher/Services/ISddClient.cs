using StarportAlliance.StarCrewLauncher.Models;

namespace StarportAlliance.StarCrewLauncher.Services;

internal interface ISddClient
{
    Task<SddAuthStatus> GetAuthStatusAsync(
        string? accountName,
        bool online = false,
        CancellationToken cancellationToken = default
    );

    void InvalidateAuthCache();

    Task<SddLoginResult> LoginWithQrAsync(
        IProgress<SddQrCode>? qr,
        CancellationToken cancellationToken = default
    );

    Task<SddLogoutResult> LogoutAsync(CancellationToken cancellationToken = default);

    Task<SddDownloadResult> DownloadAsync(
        SddDownloadRequest request,
        IProgress<SddProgress>? progress,
        CancellationToken cancellationToken = default
    );
}
