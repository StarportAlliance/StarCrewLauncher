using Windows.UI.ViewManagement;

namespace StarportAlliance.StarCrewLauncher.Services;

internal sealed class HighContrastWatcher
{
    private readonly AccessibilitySettings _settings = new();

    public bool IsEnabled => _settings.HighContrast;

    public event EventHandler? Changed;

    public void NotifyThemeChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
