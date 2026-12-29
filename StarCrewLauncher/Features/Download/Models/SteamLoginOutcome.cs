namespace StarCrewLauncher.Features.Download.Models;

internal sealed record SteamLoginOutcome(bool IsSuccess, string? AccountName, string? ErrorMessage);
