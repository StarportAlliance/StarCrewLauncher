namespace StarportAlliance.StarCrewLauncher.Services;

internal interface IExternalLauncher
{
    Task OpenUriAsync(string uri);

    Task OpenFolderAsync(string folderPath);
}
