namespace StarportAlliance.StarCrewLauncher.Models;

internal sealed record SteamLoginOutcome(bool IsSuccess, string? AccountName, string? ErrorMessage);
