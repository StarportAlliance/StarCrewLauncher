namespace StarportAlliance.StarCrewLauncher.Features.Instances;

internal static class InstanceLayout
{
    public const string StagingDirectoryName = ".staging";

    public const string MetadataDirectoryName = "SCL";

    public const string MetadataFileName = "instance.json";

    public const string ExecutableName = "Among Us.exe";

    public static string MetadataPath(string instanceDirectory) =>
        Path.Combine(instanceDirectory, MetadataDirectoryName, MetadataFileName);
}
