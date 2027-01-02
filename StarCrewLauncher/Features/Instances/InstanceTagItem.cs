namespace StarCrewLauncher.Features.Instances;

internal enum InstanceTagKind
{
    Version,
    Issue,
    Custom,
}

internal sealed record InstanceTagItem(string Text, InstanceTagKind Kind);
