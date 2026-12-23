using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;
using StarportAlliance.StarCrewLauncher.Features.Appearance;
using StarportAlliance.StarCrewLauncher.Shared.Abstractions;
using StarportAlliance.StarCrewLauncher.Shared.Models;
using StarportAlliance.StarCrewLauncher.Shared.Theme;

namespace StarportAlliance.StarCrewLauncher.Shell;

internal sealed partial class MainWindow : Window
{
    private readonly FrameNavigationService _navigation;
    private readonly IFilePickerService _filePicker;
    private readonly WindowShellService _windowShell;
    private readonly ThemeApplier _themeApplier;
    private readonly BackgroundApplier _backgroundApplier;
    private readonly InputUnfocusService _inputUnfocus;
    private readonly ToastPresenter _toastPresenter;
    private readonly RestartPromptPresenter _restartPromptPresenter;
    private readonly SplashScreenPresenter _splashPresenter;
    private NavigationTarget _currentTarget = NavigationTarget.Home;
    private bool _initialNavigated;
    private bool _startupFailed;
    private bool _isClosed;

    internal event Action<Exception>? StartupFailed;

    internal MainWindow(
        ThemeSettings themeSettings,
        SystemFontCatalog fontCatalog,
        INotificationService notifications,
        FrameNavigationService navigation,
        IFilePickerService filePicker,
        HighContrastWatcher highContrast,
        IBackdropSupport backdropSupport,
        AppRestarter restarter,
        ILogger<BackgroundApplier> backgroundLogger
    )
    {
        ArgumentNullException.ThrowIfNull(themeSettings);
        ArgumentNullException.ThrowIfNull(fontCatalog);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(filePicker);
        ArgumentNullException.ThrowIfNull(highContrast);
        ArgumentNullException.ThrowIfNull(backdropSupport);
        ArgumentNullException.ThrowIfNull(restarter);
        ArgumentNullException.ThrowIfNull(backgroundLogger);
        InitializeComponent();
        Title = "StarCrew Launcher";
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "Logo", "icon.ico"));
        if (backdropSupport.IsMicaSupported)
        {
            SystemBackdrop = new MicaBackdrop();
        }

        FrameworkElement root = (FrameworkElement)Content;
        _windowShell = new WindowShellService(this, AppTitleBar, NavView, highContrast);
        _windowShell.InitializeTitleBar();
        _themeApplier = new ThemeApplier(root, themeSettings, fontCatalog, highContrast);
        _themeApplier.Apply();
        _backgroundApplier = new BackgroundApplier(
            root,
            themeSettings,
            backdropSupport,
            highContrast,
            SolidBackgroundLayer,
            CustomSolidBackgroundLayer,
            BackgroundImage,
            ScrimLayer,
            ScrimBrush,
            SidebarMaskLayer,
            NavView,
            SidebarMaskExitStoryboard,
            (AcrylicBrush)Application.Current.Resources["SidebarPaneBrush"],
            backgroundLogger
        );
        _backgroundApplier.Apply();
        _inputUnfocus = new InputUnfocusService(root);
        _inputUnfocus.Attach();
        _toastPresenter = new ToastPresenter(
            ToastBar,
            ToastQueue,
            ToastEnterStoryboard,
            ToastExitStoryboard,
            notifications
        );
        _toastPresenter.Attach();
        _restartPromptPresenter = new RestartPromptPresenter(
            RestartBar,
            RestartButton,
            RestartBarEnterStoryboard,
            RestartBarExitStoryboard,
            restarter
        );
        _restartPromptPresenter.Attach();

        _filePicker = filePicker;
        _filePicker.AttachHostWindow(_windowShell.Handle);
        _navigation = navigation;
        _navigation.AttachMainFrame(ContentFrame);
        _navigation.MainFrameNavigated += OnMainFrameNavigated;
        _windowShell.PlaceWindow();
        _splashPresenter = new SplashScreenPresenter(
            this,
            root,
            SplashOverlay,
            SplashLogo,
            SplashLogoScale,
            SplashExitStoryboard,
            SplashSkipExitStoryboard,
            _backgroundApplier
        );
        _splashPresenter.ExitStarted += OnSplashExitStarted;
        ContentFrame.NavigationFailed += OnInitialNavigationFailed;
        _splashPresenter.Attach();
        Activated += OnFirstActivated;
        Closed += OnClosed;
    }

    private void OnFirstActivated(object sender, WindowActivatedEventArgs args)
    {
        _ = sender;
        _ = args;
        _windowShell.PlaceWindow();
        Activated -= OnFirstActivated;
    }

    private void OnClosed(object sender, WindowEventArgs args)
    {
        _ = sender;
        _ = args;
        _isClosed = true;
        ContentFrame.NavigationFailed -= OnInitialNavigationFailed;
        _splashPresenter.ExitStarted -= OnSplashExitStarted;
        _splashPresenter.Detach();
        _navigation.MainFrameNavigated -= OnMainFrameNavigated;
        _toastPresenter.Detach();
        _restartPromptPresenter.Detach();
        _inputUnfocus.Detach();
        _themeApplier.Detach();
        _backgroundApplier.Detach();
    }

    private void NavView_Loaded(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        _backgroundApplier.AttachNavigationView();
    }

    private void NavView_SelectionChanged(
        NavigationView sender,
        NavigationViewSelectionChangedEventArgs args
    )
    {
        _ = sender;
        if (!_initialNavigated)
        {
            return;
        }

        NavigationTarget target = NavigationTarget.Home;
        if (args.IsSettingsSelected)
        {
            target = NavigationTarget.Settings;
        }
        else if (args.SelectedItem is NavigationViewItem selected && selected.Tag is string tag)
        {
            target = tag switch
            {
                "Instances" => NavigationTarget.Instances,
                "Download" => NavigationTarget.Download,
                _ => NavigationTarget.Home,
            };
        }

        _navigation.NavigateTo(target, args.RecommendedNavigationTransitionInfo);
    }

    private void NavView_BackRequested(
        NavigationView sender,
        NavigationViewBackRequestedEventArgs args
    )
    {
        _ = sender;
        _ = args;
        _navigation.GoBack();
    }

    private void OnMainFrameNavigated(NavigationTarget target)
    {
        _initialNavigated = true;
        ContentFrame.NavigationFailed -= OnInitialNavigationFailed;
        _currentTarget = target;
        _backgroundApplier.SetCurrentTarget(target);
        SyncNavSelection(target);
        SyncBackButton();
    }

    private void SyncNavSelection(NavigationTarget target)
    {
        if (target == NavigationTarget.Settings)
        {
            NavView.SelectedItem = NavView.SettingsItem;
            return;
        }

        if (target is NavigationTarget.Install or NavigationTarget.InstanceDetails)
        {
            return;
        }

        string? tag = target switch
        {
            NavigationTarget.Home => "Home",
            NavigationTarget.Instances => "Instances",
            NavigationTarget.Download or NavigationTarget.Install => "Download",
            _ => null,
        };
        foreach (object item in NavView.MenuItems)
        {
            if (
                item is NavigationViewItem { Tag: string itemTag }
                && string.Equals(itemTag, tag, StringComparison.Ordinal)
            )
            {
                NavView.SelectedItem = item;
                return;
            }
        }
    }

    private void SyncBackButton() => NavView.IsBackEnabled = _navigation.CanGoBack;

    private void OnSplashExitStarted(bool animationsEnabled)
    {
        _splashPresenter.ExitStarted -= OnSplashExitStarted;
        if (_startupFailed || _isClosed)
        {
            return;
        }

        NavigationTransitionInfo transition = animationsEnabled
            ? new EntranceNavigationTransitionInfo()
            : new SuppressNavigationTransitionInfo();
        try
        {
            _navigation.NavigateTo(NavigationTarget.Home, transition);
        }
        catch (Exception exception)
        {
            ContentFrame.NavigationFailed -= OnInitialNavigationFailed;
            if (!_startupFailed)
            {
                RaiseStartupFailed(exception);
            }
        }
    }

    private void OnInitialNavigationFailed(object sender, NavigationFailedEventArgs e)
    {
        _ = sender;
        if (_initialNavigated || _isClosed || _startupFailed)
        {
            return;
        }

        e.Handled = true;
        ContentFrame.NavigationFailed -= OnInitialNavigationFailed;
        RaiseStartupFailed(e.Exception);
    }

    private void RaiseStartupFailed(Exception exception)
    {
        _startupFailed = true;
        ContentFrame.NavigationFailed -= OnInitialNavigationFailed;
        StartupFailed?.Invoke(exception);
    }

    internal void BringToForeground() => _windowShell.BringToForeground();
}
