namespace StarportAlliance.StarCrewLauncher.Platform.Models;

internal sealed record ExecutableCommand(
    string FilePath,
    IReadOnlyList<string> Arguments,
    string? StandardInput,
    bool LogOutput = true
);
