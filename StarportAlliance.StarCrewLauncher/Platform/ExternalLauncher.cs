using System.Diagnostics;
using StarportAlliance.StarCrewLauncher.Shared.Services;

namespace StarportAlliance.StarCrewLauncher.Platform;

internal sealed class ExternalLauncher
{
    private readonly AppStrings _strings;

    public ExternalLauncher(AppStrings strings)
    {
        ArgumentNullException.ThrowIfNull(strings);
        _strings = strings;
    }

    public static async Task OpenUriAsync(string uri)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(uri);
        await Windows.System.Launcher.LaunchUriAsync(new Uri(uri, UriKind.Absolute));
    }

    public async Task OpenFolderAsync(string folderPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folderPath);
        if (!Directory.Exists(folderPath))
        {
            throw new DirectoryNotFoundException(
                _strings.Format("OpenFolder_NotFoundFormat", folderPath)
            );
        }

        await Task.Run(() =>
        {
            Process.Start(new ProcessStartInfo(folderPath) { UseShellExecute = true });
        });
    }
}
