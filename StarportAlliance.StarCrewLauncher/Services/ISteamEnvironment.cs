namespace StarportAlliance.StarCrewLauncher.Services;

internal interface ISteamEnvironment
{
    IEnumerable<string?> GetRegistrySteamPaths();

    bool DirectoryExists(string path);

    bool FileExists(string path);

    string GetProgramFilesX86();

    string GetProgramFiles();
}
