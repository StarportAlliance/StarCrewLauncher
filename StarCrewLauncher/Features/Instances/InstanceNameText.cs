using StarCrewLauncher.Shared.Services;

namespace StarCrewLauncher.Features.Instances;

internal static class InstanceNameText
{
    public static string? Describe(AppStrings strings, InstanceNameIssue issue) =>
        issue switch
        {
            InstanceNameIssue.Empty => strings.GetString("Download_InstanceNameEmpty"),
            InstanceNameIssue.InvalidCharacters => strings.GetString("Install_InstanceNameInvalid"),
            InstanceNameIssue.TooLong => strings.GetString("Install_InstanceNameTooLong"),
            _ => null,
        };
}
