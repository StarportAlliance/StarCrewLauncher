namespace StarportAlliance.StarCrewLauncher.Models;

internal sealed record UpdateCheckResult(
    UpdateState State,
    string? AvailableVersion,
    string Message
);
