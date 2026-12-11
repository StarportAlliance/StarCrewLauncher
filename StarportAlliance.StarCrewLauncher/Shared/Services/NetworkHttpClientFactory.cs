using System.Net;
using StarportAlliance.StarCrewLauncher.Shared.Settings;

namespace StarportAlliance.StarCrewLauncher.Shared.Services;

internal sealed class NetworkHttpClientFactory
{
    private readonly NetworkSettings _settings;
    private readonly AppStrings _strings;

    public NetworkHttpClientFactory(NetworkSettings settings, AppStrings strings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(strings);
        _settings = settings;
        _strings = strings;
    }

    public HttpClient CreateClient()
    {
        bool custom = _settings.ProxyMode == NetworkProxyMode.Custom;
        if (custom && !_settings.IsCustomProxyConfigured)
        {
            throw new InvalidOperationException(_strings.GetString("Network_ProxyIncompleteError"));
        }

        return new HttpClient(CreateHandler(custom), disposeHandler: true);
    }

    private SocketsHttpHandler CreateHandler(bool custom) =>
        new()
        {
            UseProxy = _settings.ProxyMode != NetworkProxyMode.Off,
            Proxy = custom ? new WebProxy(_settings.ProxyHost, _settings.ProxyPort) : null,
        };
}
