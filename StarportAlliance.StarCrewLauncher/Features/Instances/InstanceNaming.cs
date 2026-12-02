namespace StarportAlliance.StarCrewLauncher.Features.Instances;

internal enum InstanceNameIssue
{
    None,

    Empty,

    InvalidCharacters,

    ReservedName,

    TooLong,
}

internal static class InstanceNaming
{
    private const int MaxLength = 64;

    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON",
        "PRN",
        "AUX",
        "NUL",
        "COM1",
        "COM2",
        "COM3",
        "COM4",
        "COM5",
        "COM6",
        "COM7",
        "COM8",
        "COM9",
        "LPT1",
        "LPT2",
        "LPT3",
        "LPT4",
        "LPT5",
        "LPT6",
        "LPT7",
        "LPT8",
        "LPT9",
    };

    public static string Normalize(string? value) => value?.Trim() ?? string.Empty;

    public static InstanceNameIssue Validate(string? value)
    {
        string name = Normalize(value);
        if (name.Length == 0)
        {
            return InstanceNameIssue.Empty;
        }

        if (name is "." or ".." || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            return InstanceNameIssue.InvalidCharacters;
        }

        if (
            string.Equals(
                name,
                InstanceLayout.StagingDirectoryName,
                StringComparison.OrdinalIgnoreCase
            )
        )
        {
            return InstanceNameIssue.InvalidCharacters;
        }

        if (name[^1] == '.')
        {
            return InstanceNameIssue.InvalidCharacters;
        }

        if (name.Length > MaxLength)
        {
            return InstanceNameIssue.TooLong;
        }

        string stem = name.Split('.')[0];
        return ReservedNames.Contains(stem)
            ? InstanceNameIssue.ReservedName
            : InstanceNameIssue.None;
    }
}
