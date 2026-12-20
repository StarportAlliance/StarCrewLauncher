using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using StarportAlliance.StarCrewLauncher.Shared.Abstractions;
using StarportAlliance.StarCrewLauncher.Shared.Models;
using StarportAlliance.StarCrewLauncher.Shared.Services;
using StarportAlliance.StarCrewLauncher.Shared.Settings;

namespace StarportAlliance.StarCrewLauncher.Features.Settings;

internal sealed partial class NetworkViewModel : ObservableObject
{
    private static readonly Uri AssetProbeUri = new(
        "https://asset.stcrew.app/versions.jsonc",
        UriKind.Absolute
    );

    private static readonly Uri SteamProbeUri = new(
        "https://api.steampowered.com/ISteamWebAPIUtil/GetServerInfo/v1/",
        UriKind.Absolute
    );

    private readonly NetworkSettings _settings;
    private readonly NetworkHttpClientFactory _clients;
    private readonly AppStrings _strings;
    private readonly INotificationService _notifications;
    private readonly ILogger<NetworkViewModel> _logger;

    public NetworkViewModel(
        NetworkSettings settings,
        NetworkHttpClientFactory clients,
        AppStrings strings,
        INotificationService notifications,
        ILogger<NetworkViewModel> logger
    )
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(clients);
        ArgumentNullException.ThrowIfNull(strings);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(logger);
        _settings = settings;
        _clients = clients;
        _strings = strings;
        _notifications = notifications;
        _logger = logger;
        SelectedProxyModeIndex = (int)_settings.ProxyMode;
    }

    public bool IsCustomProxy => _settings.ProxyMode == NetworkProxyMode.Custom;

    public bool IsDownloadBypassProxyEnabled => _settings.ProxyMode != NetworkProxyMode.Off;

    public bool CanTest => !IsTesting && (!IsCustomProxy || _settings.IsCustomProxyConfigured);

    public double TestLabelOpacity => IsTesting ? 0 : 1;

    public string ProxyHost
    {
        get => _settings.ProxyHost;
        set
        {
            string text = value ?? string.Empty;
            if (_settings.ProxyHost == text)
            {
                return;
            }

            _settings.ProxyHost = text;
            OnPropertyChanged(nameof(CanTest));
        }
    }

    public double ProxyPort
    {
        get => _settings.ProxyPort;
        set
        {
            if (!double.IsFinite(value))
            {
                return;
            }

            _settings.ProxyPort = Math.Clamp(
                (int)Math.Round(value),
                NetworkSettings.MinProxyPort,
                NetworkSettings.MaxProxyPort
            );
        }
    }

    public bool DownloadBypassProxy
    {
        get => _settings.DownloadBypassProxy;
        set
        {
            if (_settings.DownloadBypassProxy == value)
            {
                return;
            }

            _settings.DownloadBypassProxy = value;
            _logger.LogInformation("游戏下载不使用代理服务器已{State}", value ? "开启" : "关闭");
        }
    }

    public double NetworkTimeoutSeconds
    {
        get => _settings.TimeoutSeconds;
        set
        {
            if (!double.IsFinite(value))
            {
                return;
            }

            _settings.TimeoutSeconds = Math.Clamp(
                (int)Math.Round(value),
                NetworkSettings.MinTimeoutSeconds,
                NetworkSettings.MaxTimeoutSeconds
            );
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCustomProxy))]
    [NotifyPropertyChangedFor(nameof(IsDownloadBypassProxyEnabled))]
    [NotifyPropertyChangedFor(nameof(CanTest))]
    public partial int SelectedProxyModeIndex { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanTest))]
    [NotifyPropertyChangedFor(nameof(TestLabelOpacity))]
    public partial bool IsTesting { get; set; }

    [RelayCommand]
    private async Task TestConnectionAsync()
    {
        if (IsTesting)
        {
            return;
        }

        IsTesting = true;
        try
        {
            (bool assetOk, string assetText) = await ProbeAsync(AssetProbeUri);
            (bool steamOk, string steamText) = await ProbeAsync(SteamProbeUri);
            string message = _strings.Format(
                "Network_TestResultFormat",
                _strings.GetString("Network_TestAssetTarget"),
                assetText,
                _strings.GetString("Network_TestSteamTarget"),
                steamText
            );
            _logger.LogInformation("代理连通性测试：{Result}", message);
            _notifications.Notify(
                _strings.GetString("Network_TestNotificationTitle"),
                message,
                assetOk && steamOk ? NotificationSeverity.Success : NotificationSeverity.Error
            );
        }
        finally
        {
            IsTesting = false;
        }
    }

    partial void OnSelectedProxyModeIndexChanged(int value)
    {
        if (value is < 0 or > 2)
        {
            return;
        }

        NetworkProxyMode mode = (NetworkProxyMode)value;
        if (_settings.ProxyMode == mode)
        {
            return;
        }

        _settings.ProxyMode = mode;
        _logger.LogInformation("代理模式已切换为 {Mode}", mode);
    }

    private async Task<(bool Ok, string Text)> ProbeAsync(Uri uri)
    {
        try
        {
            using HttpClient client = _clients.CreateClient();
            using CancellationTokenSource timeout = new(
                TimeSpan.FromSeconds(_settings.TimeoutSeconds)
            );
            long started = Stopwatch.GetTimestamp();
            using HttpResponseMessage response = await client.GetAsync(uri, timeout.Token);
            long milliseconds = (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            return response.IsSuccessStatusCode
                ? (true, _strings.Format("Network_TestSuccessFormat", milliseconds))
                : (
                    false,
                    _strings.Format("Network_TestHttpStatusFormat", (int)response.StatusCode)
                );
        }
        catch (OperationCanceledException)
        {
            return (false, _strings.Format("Network_TestTimeoutFormat", _settings.TimeoutSeconds));
        }
        catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException)
        {
            return (false, _strings.Format("Network_TestErrorFormat", ex.Message));
        }
    }
}
