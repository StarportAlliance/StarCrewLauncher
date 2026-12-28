namespace StarportAlliance.StarCrewLauncher.Shared.Settings;

internal sealed class LauncherSettings
{
    public const string SteamAccountNameKey = "SteamAccountName";
    public const string LastInstanceIdKey = "LastInstanceId";

    private readonly IDictionary<string, object> _store;

    public LauncherSettings(IDictionary<string, object> store)
    {
        ArgumentNullException.ThrowIfNull(store);
        _store = store;
    }

    public string? SteamAccountName
    {
        get => Read(SteamAccountNameKey);
        set => Write(SteamAccountNameKey, value);
    }

    public string? LastInstanceId
    {
        get => Read(LastInstanceIdKey);
        set => Write(LastInstanceIdKey, value);
    }

    private string? Read(string key) =>
        _store.TryGetValue(key, out object? raw)
        && raw is string text
        && !string.IsNullOrWhiteSpace(text)
            ? text
            : null;

    private void Write(string key, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            _store.Remove(key);
            return;
        }

        if (string.Equals(Read(key), value, StringComparison.Ordinal))
        {
            return;
        }

        _store[key] = value;
    }
}
