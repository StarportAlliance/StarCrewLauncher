using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using StarCrewLauncher;
using StarCrewLauncher.Shell;

namespace StarCrewLauncher.Features.Appearance;

internal sealed partial class AppearancePage : Page
{
    private HighContrastWatcher? _highContrast;
    private BackgroundCardViewModel? _customCard;

    public AppearancePage()
    {
        InitializeComponent();
    }

    internal AppearanceViewModel? ViewModel { get; private set; }

    public List<BackgroundCardViewModel> BackgroundImageCards { get; private set; } = new();

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = e.Parameter as AppearanceViewModel;
        if (ViewModel is not null)
        {
            _customCard = new BackgroundCardViewModel(ViewModel);
            BackgroundImageCards = new List<BackgroundCardViewModel>(ViewModel.BuiltInBackgrounds)
            {
                _customCard,
            };
        }

        Bindings.Update();

        _highContrast = App.Services.GetRequiredService<HighContrastWatcher>();
        _highContrast.Changed += OnHighContrastChanged;
        UpdateHighContrast();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        _customCard?.Detach();
        _customCard = null;

        if (_highContrast is not null)
        {
            _highContrast.Changed -= OnHighContrastChanged;
            _highContrast = null;
        }

        base.OnNavigatedFrom(e);
    }

    private void OnHighContrastChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        UpdateHighContrast();
    }

    private void UpdateHighContrast()
    {
        bool highContrast = _highContrast?.IsEnabled == true;
        AccentHighContrastBar.IsOpen = highContrast;
        AccentHighContrastBar.Visibility = highContrast ? Visibility.Visible : Visibility.Collapsed;
        AccentLightCard.IsEnabled = !highContrast;
        AccentDarkCard.IsEnabled = !highContrast;
    }
}
