using StarCrewLauncher.Shared.Services;

namespace StarCrewLauncher.Features.Instances;

internal static class InstanceCustomTagText
{
    public static string? Describe(AppStrings strings, CustomTagIssue issue) =>
        issue switch
        {
            CustomTagIssue.InvalidCharacters => strings.GetString(
                "Instances_CustomTagInvalidChars"
            ),
            CustomTagIssue.TooLong => strings.Format(
                "Instances_CustomTagTooLongFormat",
                CustomTagRules.MaxLength
            ),
            CustomTagIssue.Duplicate => strings.GetString("Instances_CustomTagDuplicate"),
            CustomTagIssue.LimitReached => strings.GetString("Instances_CustomTagsLimitHint"),
            _ => null,
        };
}
