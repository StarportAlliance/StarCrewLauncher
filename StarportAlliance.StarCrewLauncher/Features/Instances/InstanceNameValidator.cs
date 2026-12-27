using StarportAlliance.StarCrewLauncher.Shared.Services;

namespace StarportAlliance.StarCrewLauncher.Features.Instances;

internal readonly record struct InstanceNameValidationResult(string? ErrorMessage, bool IsUnchanged)
{
    public bool CanSubmit => ErrorMessage is null && !IsUnchanged;
}

internal static class InstanceNameValidator
{
    public static InstanceNameValidationResult Validate(
        AppStrings strings,
        InstanceCatalog instances,
        string? value,
        string? currentName = null,
        string? currentDirectory = null
    )
    {
        ArgumentNullException.ThrowIfNull(strings);
        ArgumentNullException.ThrowIfNull(instances);

        string candidate = InstanceNaming.Normalize(value);
        InstanceNameIssue issue = InstanceNaming.Validate(candidate);
        if (issue != InstanceNameIssue.None)
        {
            return new InstanceNameValidationResult(
                InstanceNameText.Describe(strings, issue),
                false
            );
        }

        if (
            currentName is not null
            && string.Equals(currentName, candidate, StringComparison.Ordinal)
        )
        {
            return new InstanceNameValidationResult(null, true);
        }

        return instances.IsNameTaken(candidate, currentDirectory)
            ? new InstanceNameValidationResult(
                strings.GetString("Install_InstanceNameDuplicate"),
                false
            )
            : new InstanceNameValidationResult(null, false);
    }
}
