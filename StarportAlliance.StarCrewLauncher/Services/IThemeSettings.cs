using StarportAlliance.StarCrewLauncher.Models;

namespace StarportAlliance.StarCrewLauncher.Services;

internal interface IThemeSettings
{
    event EventHandler<AppTheme>? ThemeChanged;

    event EventHandler? AccentColorsChanged;

    event EventHandler? DisplayFontChanged;

    event EventHandler? ScrimTintOpacityChanged;

    event EventHandler? SidebarMaskChanged;

    event EventHandler? SidebarMaskTightToWindowChanged;

    AppTheme Theme { get; set; }

    string? LightAccentColor { get; set; }

    string? DarkAccentColor { get; set; }

    string? DisplayFont { get; set; }

    BackgroundKind Background { get; set; }

    string? SolidBackgroundColor { get; set; }

    bool SolidBackgroundFollowsTheme { get; set; }

    string? BackgroundImagePath { get; set; }

    string? BuiltInBackgroundId { get; set; }

    bool UseCustomBackgroundImage { get; set; }

    double ScrimTintOpacity { get; set; }

    bool SidebarMask { get; set; }

    bool SidebarMaskTightToWindow { get; set; }
}
