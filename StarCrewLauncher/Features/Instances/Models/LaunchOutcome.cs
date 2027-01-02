namespace StarCrewLauncher.Features.Instances.Models;

internal sealed record LaunchOutcome(
    bool IsSuccess,
    string Message,
    LaunchFailureKind FailureKind = LaunchFailureKind.None,
    bool IsCancelled = false
);
