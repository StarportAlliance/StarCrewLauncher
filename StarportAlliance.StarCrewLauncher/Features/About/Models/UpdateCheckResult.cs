namespace StarportAlliance.StarCrewLauncher.Features.About.Models;

internal sealed record UpdateCheckResult(
    UpdateState State,
    string? AvailableVersion,
    string Message
);
