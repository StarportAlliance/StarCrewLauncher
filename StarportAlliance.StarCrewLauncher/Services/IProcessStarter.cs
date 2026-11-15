namespace StarportAlliance.StarCrewLauncher.Services;

internal interface IProcessStarter
{
    bool TryStart(string fileName, string workingDirectory, out string? error);
}
