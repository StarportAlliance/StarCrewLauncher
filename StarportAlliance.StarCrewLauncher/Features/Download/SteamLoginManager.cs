using Microsoft.Extensions.Logging;
using StarportAlliance.StarCrewLauncher.Features.Download.Models;
using StarportAlliance.StarCrewLauncher.Shared.Models;
using StarportAlliance.StarCrewLauncher.Shared.Services;
using StarportAlliance.StarCrewLauncher.Shared.Settings;

namespace StarportAlliance.StarCrewLauncher.Features.Download;

internal sealed class SteamLoginManager
{
    private readonly SddClient _sdd;
    private readonly LauncherSettingsStore _settings;
    private readonly AppStrings _strings;
    private readonly ILogger<SteamLoginManager> _logger;

    public SteamLoginManager(
        SddClient sdd,
        LauncherSettingsStore settings,
        AppStrings strings,
        ILogger<SteamLoginManager> logger
    )
    {
        ArgumentNullException.ThrowIfNull(sdd);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(strings);
        ArgumentNullException.ThrowIfNull(logger);
        _sdd = sdd;
        _settings = settings;
        _strings = strings;
        _logger = logger;
    }

    public async Task<SteamLoginOutcome> LoginWithQrAsync(
        IProgress<SddQrCode>? qr = null,
        CancellationToken cancellationToken = default
    )
    {
        _logger.LogInformation("开始二维码登录");

        try
        {
            SddLoginResult result = await _sdd.LoginWithQrAsync(qr, cancellationToken);
            if (!result.IsSuccess)
            {
                string message = result.ErrorMessage ?? _strings.GetString("Download_UnknownError");
                _logger.LogWarning("二维码登录失败：{Reason}", LogRedaction.Scrub(message));
                return new SteamLoginOutcome(false, null, message);
            }

            LauncherSettings settings = _settings.Load();
            _settings.Save(settings with { SteamAccountName = result.AccountName });
            _logger.LogInformation(
                "二维码登录成功 {Account}",
                LogRedaction.MaskAccountName(result.AccountName!)
            );
            return new SteamLoginOutcome(true, result.AccountName, null);
        }
        catch (OperationCanceledException)
        {
            return new SteamLoginOutcome(false, null, _strings.GetString("Download_Cancelled"));
        }
    }
}
