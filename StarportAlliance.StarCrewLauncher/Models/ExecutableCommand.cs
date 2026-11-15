namespace StarportAlliance.StarCrewLauncher.Models;

internal sealed record ExecutableCommand(
    string FilePath,
    IReadOnlyList<string> Arguments,
    string? StandardInput,
    bool LogOutput = true
);
