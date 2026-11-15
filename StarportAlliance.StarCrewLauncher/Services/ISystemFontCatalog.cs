using StarportAlliance.StarCrewLauncher.Models;

namespace StarportAlliance.StarCrewLauncher.Services;

internal interface ISystemFontCatalog
{
    IReadOnlyList<FontOption> GetFonts();
}
