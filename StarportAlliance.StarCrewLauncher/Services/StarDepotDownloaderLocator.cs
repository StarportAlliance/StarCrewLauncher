namespace StarportAlliance.StarCrewLauncher.Services;

internal sealed class StarDepotDownloaderLocator
{
    private readonly string _directory;

    public StarDepotDownloaderLocator()
        : this(Path.Combine(AppContext.BaseDirectory, "Tools", "StarDepotDownloader")) { }

    internal StarDepotDownloaderLocator(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        _directory = directory;
    }

    internal string Find()
    {
        string path = Path.Combine(_directory, "StarDepotDownloader.exe");
        return File.Exists(path)
            ? path
            : throw new FileNotFoundException(
                $"未找到内置的 StarDepotDownloader：{path}。安装可能不完整，或文件被杀毒软件隔离。",
                path
            );
    }
}
