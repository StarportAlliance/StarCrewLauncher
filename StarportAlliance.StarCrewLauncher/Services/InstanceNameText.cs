namespace StarportAlliance.StarCrewLauncher.Services;

internal static class InstanceNameText
{
    public static string? Describe(IAppStrings strings, InstanceNameIssue issue) =>
        issue switch
        {
            InstanceNameIssue.Empty => strings.GetString("Download_InstanceNameEmpty"),
            InstanceNameIssue.InvalidCharacters => strings.GetString("Install_InstanceNameInvalid"),
            InstanceNameIssue.ReservedName => strings.GetString("Install_InstanceNameReserved"),
            InstanceNameIssue.TooLong => strings.GetString("Install_InstanceNameTooLong"),
            _ => null,
        };
}
