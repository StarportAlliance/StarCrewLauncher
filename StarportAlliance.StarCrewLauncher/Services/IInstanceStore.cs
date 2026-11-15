using StarportAlliance.StarCrewLauncher.Models;

namespace StarportAlliance.StarCrewLauncher.Services;

internal interface IInstanceStore
{
    LauncherState Load();

    bool Save(LauncherState state);
}
