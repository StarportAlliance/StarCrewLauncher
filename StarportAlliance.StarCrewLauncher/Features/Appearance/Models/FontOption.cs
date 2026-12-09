namespace StarportAlliance.StarCrewLauncher.Features.Appearance.Models;

internal sealed record FontOption(string DisplayName, string OriginalName, string? FamilyName)
{
    public bool IsDefault => FamilyName is null;
}
