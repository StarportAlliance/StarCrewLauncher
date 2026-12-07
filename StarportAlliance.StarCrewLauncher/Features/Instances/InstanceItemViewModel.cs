using StarportAlliance.StarCrewLauncher.Features.Instances.Models;
using StarportAlliance.StarCrewLauncher.Shared.Services;

namespace StarportAlliance.StarCrewLauncher.Features.Instances;

internal sealed class InstanceItemViewModel
{
    public InstanceItemViewModel(GameInstance instance, AppStrings strings)
    {
        ArgumentNullException.ThrowIfNull(instance);
        ArgumentNullException.ThrowIfNull(strings);
        Instance = instance;
        VersionTag = instance.GameVersionLabel ?? strings.GetString("Instances_UnknownVersion");
        HasIssue = instance.State != InstanceState.Ready;
        IssueText = HasIssue ? InstanceStateText.Get(strings, instance.State) : string.Empty;
    }

    public GameInstance Instance { get; }

    public string Name => Instance.Name;

    public string VersionTag { get; }

    public bool HasIssue { get; }

    public string IssueText { get; }
}
