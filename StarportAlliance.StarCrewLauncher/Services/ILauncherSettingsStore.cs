using StarportAlliance.StarCrewLauncher.Models;

namespace StarportAlliance.StarCrewLauncher.Services;

internal interface ILauncherSettingsStore
{
    LauncherSettings Load();

    bool Save(LauncherSettings settings);
}
