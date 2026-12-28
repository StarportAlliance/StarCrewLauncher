using StarportAlliance.StarCrewLauncher.Features.Instances.Models;
using StarportAlliance.StarCrewLauncher.Shared.Services;

namespace StarportAlliance.StarCrewLauncher.Features.Instances;

internal static class InstanceStateText
{
    public static string Get(AppStrings strings, InstanceState state) =>
        strings.GetString(
            state switch
            {
                InstanceState.Ready => "Instances_StateReady",
                InstanceState.MissingExecutable => "Instances_StateMissingExecutable",
                InstanceState.MissingDirectory => "Instances_StateMissingDirectory",
                InstanceState.InvalidMetadata => "Instances_StateInvalidMetadata",
                _ => "Instances_StateInvalidMetadata",
            }
        );
}
