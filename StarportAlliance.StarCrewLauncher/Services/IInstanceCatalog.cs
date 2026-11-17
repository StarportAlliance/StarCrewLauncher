using StarportAlliance.StarCrewLauncher.Models;

namespace StarportAlliance.StarCrewLauncher.Services;

internal interface IInstanceCatalog
{
    IReadOnlyList<GameInstance> Load();

    bool IsNameTaken(string name);

    void Rename(GameInstance instance, string newName);

    void Delete(GameInstance instance);

    bool UpdateLastLaunched(GameInstance instance, DateTimeOffset launchedAt);

    void CleanStaging();
}
