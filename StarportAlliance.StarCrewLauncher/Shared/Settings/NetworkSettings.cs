namespace StarportAlliance.StarCrewLauncher.Shared.Settings;

internal sealed class NetworkSettings
{
    public const string AuthCacheSecondsKey = "AuthStatusCacheSeconds";
    public const int DefaultAuthCacheSeconds = 60;
    public const int MinAuthCacheSeconds = 0;
    public const int MaxAuthCacheSeconds = 86400;

    public const string TimeoutSecondsKey = "NetworkTimeoutSeconds";
    public const int DefaultTimeoutSeconds = 6;
    public const int MinTimeoutSeconds = 1;
    public const int MaxTimeoutSeconds = 30;

    public const string ProxyModeKey = "NetworkProxyMode";
    public const string ProxyHostKey = "NetworkProxyHost";
    public const string ProxyPortKey = "NetworkProxyPort";
    public const string DownloadBypassProxyKey = "NetworkDownloadBypassProxy";
    public const int DefaultProxyPort = 8080;
    public const int MinProxyPort = 1;
    public const int MaxProxyPort = 65535;

    private readonly IDictionary<string, object> _store;

    public NetworkSettings(IDictionary<string, object> store)
    {
        ArgumentNullException.ThrowIfNull(store);
        _store = store;
    }

    public int AuthCacheSeconds
    {
        get =>
            Read(
                AuthCacheSecondsKey,
                DefaultAuthCacheSeconds,
                MinAuthCacheSeconds,
                MaxAuthCacheSeconds
            );
        set => Write(AuthCacheSecondsKey, value, MinAuthCacheSeconds, MaxAuthCacheSeconds);
    }

    public int TimeoutSeconds
    {
        get => Read(TimeoutSecondsKey, DefaultTimeoutSeconds, MinTimeoutSeconds, MaxTimeoutSeconds);
        set => Write(TimeoutSecondsKey, value, MinTimeoutSeconds, MaxTimeoutSeconds);
    }

    public NetworkProxyMode ProxyMode
    {
        get => ReadProxyMode();
        set => _store[ProxyModeKey] = value.ToString();
    }

    public string ProxyHost
    {
        get =>
            _store.TryGetValue(ProxyHostKey, out object? raw) && raw is string text
                ? text
                : string.Empty;
        set => _store[ProxyHostKey] = (value ?? string.Empty).Trim();
    }

    public int ProxyPort
    {
        get => Read(ProxyPortKey, DefaultProxyPort, MinProxyPort, MaxProxyPort);
        set => Write(ProxyPortKey, value, MinProxyPort, MaxProxyPort);
    }

    public bool DownloadBypassProxy
    {
        get => ReadBool(DownloadBypassProxyKey);
        set => _store[DownloadBypassProxyKey] = value;
    }

    public bool IsCustomProxyConfigured =>
        ProxyMode == NetworkProxyMode.Custom && ProxyHost.Length > 0;

    private NetworkProxyMode ReadProxyMode()
    {
        if (!_store.TryGetValue(ProxyModeKey, out object? raw) || raw is not string text)
        {
            return NetworkProxyMode.Off;
        }

        return
            Enum.TryParse(text, ignoreCase: true, out NetworkProxyMode mode) && Enum.IsDefined(mode)
            ? mode
            : NetworkProxyMode.Off;
    }

    private bool ReadBool(string key)
    {
        if (!_store.TryGetValue(key, out object? raw))
        {
            return false;
        }

        return raw switch
        {
            bool value => value,
            string text when bool.TryParse(text, out bool parsed) => parsed,
            _ => false,
        };
    }

    private int Read(string key, int fallback, int min, int max)
    {
        if (!_store.TryGetValue(key, out object? raw))
        {
            return fallback;
        }

        int? value = raw switch
        {
            int number => number,
            double number => (int)number,
            string text when int.TryParse(text, out int parsed) => parsed,
            _ => null,
        };
        return value is null ? fallback : Math.Clamp(value.Value, min, max);
    }

    private void Write(string key, int value, int min, int max)
    {
        if (value < min || value > max)
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "网络设置超出允许范围。");
        }

        _store[key] = value;
    }
}
