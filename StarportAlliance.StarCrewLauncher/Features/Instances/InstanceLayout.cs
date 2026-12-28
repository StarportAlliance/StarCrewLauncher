namespace StarportAlliance.StarCrewLauncher.Features.Instances;

internal static class InstanceLayout
{
    public const string StagingDirectoryName = ".staging";

    public const string ExecutableName = "Among Us.exe";

    public static string FormatId(Guid id) => id.ToString("D").ToUpperInvariant();
}
