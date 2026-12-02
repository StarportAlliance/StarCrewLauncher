namespace StarportAlliance.StarCrewLauncher.Platform.Models;

internal sealed record ExecutableOutcome(
    int ExitCode,
    IReadOnlyList<string> OutputLines,
    IReadOnlyList<string> ErrorLines
);
