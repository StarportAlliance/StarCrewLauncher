namespace StarportAlliance.StarCrewLauncher.Services;

internal interface IBackgroundImageStore
{
    Task<string> ImportAsync(string sourcePath);

    void Delete(string path);
}
