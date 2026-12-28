namespace StarportAlliance.StarCrewLauncher.Features.Instances;

internal enum InstanceNameIssue
{
    None,

    Empty,

    InvalidCharacters,

    TooLong,
}

internal static class InstanceNaming
{
    private const int MaxLength = 64;

    public static string Normalize(string? value) => value?.Trim() ?? string.Empty;

    public static InstanceNameIssue Validate(string? value)
    {
        string name = Normalize(value);
        if (name.Length == 0)
        {
            return InstanceNameIssue.Empty;
        }

        if (name.Any(char.IsControl))
        {
            return InstanceNameIssue.InvalidCharacters;
        }

        return name.Length > MaxLength ? InstanceNameIssue.TooLong : InstanceNameIssue.None;
    }
}
