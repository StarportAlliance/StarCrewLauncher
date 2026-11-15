namespace StarportAlliance.StarCrewLauncher;

internal interface IAppStrings
{
    string GetString(string key);

    string Format(string key, params object?[] args);
}
