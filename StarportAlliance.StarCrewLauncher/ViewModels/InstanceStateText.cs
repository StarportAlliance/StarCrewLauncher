using StarportAlliance.StarCrewLauncher.Models;

namespace StarportAlliance.StarCrewLauncher.ViewModels;

internal static class InstanceStateText
{
    public static string Get(IAppStrings strings, InstanceState state) =>
        strings.GetString(
            state switch
            {
                InstanceState.Ready => "Instances_StateReady",
                InstanceState.MissingExecutable => "Instances_StateMissingExecutable",
                InstanceState.InvalidMetadata => "Instances_StateInvalidMetadata",
                _ => "Instances_StateInvalidMetadata",
            }
        );
}
