using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Xml.Linq;
using Microsoft.Extensions.Logging;
using StarportAlliance.StarCrewLauncher;
using StarportAlliance.StarCrewLauncher.Shared.Services;
using StarportAlliance.StarCrewLauncher.Shared.Settings;
using Windows.ApplicationModel;

namespace StarportAlliance.StarCrewLauncher.Features.About;

internal sealed class AppInstallerUpdateClient
{
    public const string DefaultFeedBaseUrl = "https://asset.stcrew.app/launcher/msix";

    private readonly NetworkHttpClientFactory _clients;
    private readonly Uri _appInstallerUri;
    private readonly NetworkSettings _network;
    private readonly AppStrings _strings;
    private readonly ILogger<AppInstallerUpdateClient> _logger;

    public AppInstallerUpdateClient(
        string feedBaseUrl,
        NetworkSettings network,
        NetworkHttpClientFactory clients,
        AppStrings strings,
        ILogger<AppInstallerUpdateClient> logger
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(feedBaseUrl);
        ArgumentNullException.ThrowIfNull(network);
        ArgumentNullException.ThrowIfNull(clients);
        ArgumentNullException.ThrowIfNull(strings);
        ArgumentNullException.ThrowIfNull(logger);
        string arch =
            RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "arm64" : "x64";
        _appInstallerUri = new Uri($"{feedBaseUrl.TrimEnd('/')}/{arch}.appinstaller");
        _network = network;
        _clients = clients;
        _strings = strings;
        _logger = logger;
    }

    public static string CurrentVersion
    {
        get
        {
            PackageVersion version = Package.Current.Id.Version;
            return $"{version.Major}.{version.Minor}.{version.Build}.{version.Revision}";
        }
    }

    public async Task<string?> CheckForUpdatesAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken
        );
        timeout.CancelAfter(TimeSpan.FromSeconds(_network.TimeoutSeconds));

        string document;
        try
        {
            using HttpClient client = _clients.CreateClient();
            document = await client
                .GetStringAsync(_appInstallerUri, timeout.Token)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException(_strings.GetString("Network_Timeout"));
        }

        XDocument xml = XDocument.Parse(document);
        string? remoteText = xml.Root?.Attribute("Version")?.Value;
        if (!Version.TryParse(remoteText, out Version? remote))
        {
            _logger.LogWarning("更新清单缺少有效版本号：{Url}", _appInstallerUri);
            return null;
        }

        if (!Version.TryParse(CurrentVersion, out Version? current))
        {
            return remoteText;
        }

        return remote > current ? remoteText : null;
    }

    public Task OpenInstallerAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _logger.LogInformation("打开系统安装程序：{Url}", _appInstallerUri);
        Process.Start(
            new ProcessStartInfo($"ms-appinstaller:?source={_appInstallerUri.AbsoluteUri}")
            {
                UseShellExecute = true,
            }
        );
        return Task.CompletedTask;
    }
}
