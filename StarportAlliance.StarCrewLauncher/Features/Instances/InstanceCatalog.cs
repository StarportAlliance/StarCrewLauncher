using Microsoft.Extensions.Logging;
using StarportAlliance.StarCrewLauncher.Features.Instances.Models;

namespace StarportAlliance.StarCrewLauncher.Features.Instances;

internal sealed class InstanceCatalog
{
    private readonly string _instancesRoot;
    private readonly ILogger<InstanceCatalog> _logger;

    public InstanceCatalog(string instancesRoot, ILogger<InstanceCatalog> logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(instancesRoot);
        ArgumentNullException.ThrowIfNull(logger);
        _instancesRoot = instancesRoot;
        _logger = logger;
    }

    public IReadOnlyList<GameInstance> Load()
    {
        List<GameInstance> instances = [];
        try
        {
            if (!Directory.Exists(_instancesRoot))
            {
                return instances;
            }

            foreach (string directory in Directory.EnumerateDirectories(_instancesRoot))
            {
                string name = Path.GetFileName(directory);
                if (
                    string.Equals(
                        name,
                        InstanceLayout.StagingDirectoryName,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                {
                    continue;
                }

                string metadataPath = InstanceLayout.MetadataPath(directory);
                if (!File.Exists(metadataPath))
                {
                    continue;
                }

                InstanceMetadata? metadata = InstanceMetadataFile.Read(directory);
                if (metadata is null)
                {
                    instances.Add(
                        new GameInstance(
                            name,
                            directory,
                            InstanceState.InvalidMetadata,
                            null,
                            null,
                            null,
                            null
                        )
                    );
                    continue;
                }

                bool executableExists = File.Exists(
                    Path.Combine(directory, InstanceLayout.ExecutableName)
                );
                instances.Add(
                    new GameInstance(
                        name,
                        directory,
                        executableExists ? InstanceState.Ready : InstanceState.MissingExecutable,
                        metadata.ManifestId,
                        metadata.GameVersionLabel,
                        metadata.CreatedAt,
                        metadata.LastLaunchedAt
                    )
                );
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "扫描实例根目录 {Root} 失败", _instancesRoot);
            return instances;
        }

        instances.Sort(
            (left, right) => StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name)
        );
        return instances;
    }

    public bool IsNameTaken(string name, string? excludeDirectory = null)
    {
        string candidate = InstanceNaming.Normalize(name);
        if (candidate.Length == 0)
        {
            return false;
        }

        string target = Path.TrimEndingDirectorySeparator(
            Path.GetFullPath(Path.Combine(_instancesRoot, candidate))
        );
        if (
            excludeDirectory is not null
            && string.Equals(
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(excludeDirectory)),
                target,
                StringComparison.OrdinalIgnoreCase
            )
        )
        {
            return false;
        }

        return Directory.Exists(target);
    }

    public void Rename(GameInstance instance, string newName)
    {
        ArgumentNullException.ThrowIfNull(instance);

        string target = Path.Combine(_instancesRoot, InstanceNaming.Normalize(newName));
        Directory.Move(instance.InstallDirectory, target);
        _logger.LogInformation("实例 {OldName} 已重命名为 {NewName}", instance.Name, newName);
    }

    public void Delete(GameInstance instance)
    {
        ArgumentNullException.ThrowIfNull(instance);

        Directory.Delete(instance.InstallDirectory, recursive: true);
        _logger.LogInformation("已删除实例 {Name}", instance.Name);
    }

    public bool UpdateLastLaunched(GameInstance instance, DateTimeOffset launchedAt)
    {
        ArgumentNullException.ThrowIfNull(instance);

        if (
            instance.ManifestId is not { } manifestId
            || instance.GameVersionLabel is not { } versionLabel
            || instance.CreatedAt is not { } createdAt
        )
        {
            return false;
        }

        InstanceMetadata metadata = new(
            InstanceMetadata.CurrentVersion,
            manifestId,
            versionLabel,
            createdAt,
            launchedAt
        );
        bool written = InstanceMetadataFile.Write(instance.InstallDirectory, metadata);
        if (!written)
        {
            _logger.LogWarning("写入实例 {Name} 的启动时间失败", instance.Name);
        }

        return written;
    }

    public void CleanStaging()
    {
        string stagingRoot = Path.Combine(_instancesRoot, InstanceLayout.StagingDirectoryName);
        try
        {
            if (!Directory.Exists(stagingRoot))
            {
                return;
            }

            Directory.Delete(stagingRoot, recursive: true);
            _logger.LogInformation("已清理残留的安装暂存目录");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "清理安装暂存目录失败");
        }
    }
}
