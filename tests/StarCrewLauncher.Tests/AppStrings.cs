namespace StarportAlliance.StarCrewLauncher.Shared.Services;

internal sealed class AppStrings
{
    private readonly string _prefix = string.Empty;

    public string GetString(string key) => _prefix + key;
}
