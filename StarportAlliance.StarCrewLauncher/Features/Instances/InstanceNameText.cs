using StarportAlliance.StarCrewLauncher.Shared.Services;

namespace StarportAlliance.StarCrewLauncher.Features.Instances;

internal static class InstanceNameText
{
    public static string? Describe(AppStrings strings, InstanceNameIssue issue) =>
        issue switch
        {
            InstanceNameIssue.Empty => strings.GetString("Download_InstanceNameEmpty"),
            InstanceNameIssue.InvalidCharacters => strings.GetString("Install_InstanceNameInvalid"),
            InstanceNameIssue.TrailingSpaceOrPeriod => strings.GetString(
                "Install_InstanceNameTrailingSpaceOrPeriod"
            ),
            InstanceNameIssue.ReservedName => strings.GetString("Install_InstanceNameReserved"),
            InstanceNameIssue.TooLong => strings.GetString("Install_InstanceNameTooLong"),
            _ => null,
        };
}
