using Windows.UI.ViewManagement;

namespace StarCrewLauncher.Shell;

internal sealed class HighContrastWatcher
{
    private readonly AccessibilitySettings _settings = new();

    public bool IsEnabled => _settings.HighContrast;

    public event EventHandler? Changed;

    public void NotifyThemeChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
