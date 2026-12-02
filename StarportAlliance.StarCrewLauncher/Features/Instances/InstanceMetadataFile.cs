using System.Text.Json;
using StarportAlliance.StarCrewLauncher.Features.Instances.Models;

namespace StarportAlliance.StarCrewLauncher.Features.Instances;

internal static class InstanceMetadataFile
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public static InstanceMetadata? Read(string instanceDirectory)
    {
        string path = InstanceLayout.MetadataPath(instanceDirectory);
        try
        {
            string json = File.ReadAllText(path);
            InstanceMetadata? metadata = JsonSerializer.Deserialize<InstanceMetadata>(
                json,
                Options
            );
            if (
                metadata is null
                || metadata.Version <= 0
                || metadata.ManifestId <= 0
                || string.IsNullOrWhiteSpace(metadata.GameVersionLabel)
                || metadata.CreatedAt == default
            )
            {
                return null;
            }

            return metadata;
        }
        catch (Exception ex)
            when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    public static bool Write(string instanceDirectory, InstanceMetadata metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        string path = InstanceLayout.MetadataPath(instanceDirectory);
        try
        {
            string? directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string tempPath = path + ".tmp";
            File.WriteAllText(tempPath, JsonSerializer.Serialize(metadata, Options));
            File.Move(tempPath, path, overwrite: true);
            return true;
        }
        catch (Exception ex)
            when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return false;
        }
    }
}
