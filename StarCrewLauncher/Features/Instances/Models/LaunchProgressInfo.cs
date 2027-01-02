namespace StarCrewLauncher.Features.Instances.Models;

internal sealed record LaunchProgressInfo(LaunchStage Stage, string Message, bool CanCancel = true);
