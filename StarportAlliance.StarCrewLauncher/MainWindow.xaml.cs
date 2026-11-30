using System.Runtime.InteropServices;
using CommunityToolkit.WinUI.Behaviors;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using StarportAlliance.StarCrewLauncher.Models;
using StarportAlliance.StarCrewLauncher.Services;
using Windows.Graphics;
using Windows.System;
using WinRT.Interop;

namespace StarportAlliance.StarCrewLauncher;

public sealed partial class MainWindow : Window
{
    private const int MinWidthPx = 1280;
    private const int MinHeightPx = 720;

    private static readonly Windows.UI.Color SolidBackgroundLight = Windows.UI.Color.FromArgb(
        255,
        243,
        243,
        243
    );
    private static readonly Windows.UI.Color SolidBackgroundDark = Windows.UI.Color.FromArgb(
        255,
        32,
        32,
        32
    );
    private static readonly Windows.UI.Color ScrimTintLight = Windows.UI.Color.FromArgb(
        255,
        252,
        252,
        252
    );
    private static readonly Windows.UI.Color ScrimTintDark = Windows.UI.Color.FromArgb(
        255,
        32,
        32,
        32
    );
    private static readonly Windows.UI.Color SidebarMaskTintLight = Windows.UI.Color.FromArgb(
        255,
        243,
        243,
        243
    );
    private static readonly Windows.UI.Color SidebarMaskTintDark = Windows.UI.Color.FromArgb(
        255,
        32,
        32,
        32
    );
    private static readonly Windows.UI.Color SidebarMaskFallbackLight = Windows.UI.Color.FromArgb(
        208,
        243,
        243,
        243
    );
    private static readonly Windows.UI.Color SidebarMaskFallbackDark = Windows.UI.Color.FromArgb(
        170,
        32,
        32,
        32
    );
    private static readonly string[] AccentResourceKeys =
    [
        "SystemAccentColor",
        "SystemAccentColorLight1",
        "SystemAccentColorLight2",
        "SystemAccentColorLight3",
        "SystemAccentColorDark1",
        "SystemAccentColorDark2",
        "SystemAccentColorDark3",
    ];

    private readonly IThemeSettings _themeSettings;
    private readonly ISystemFontCatalog _fontCatalog;
    private readonly IBackdropSupport _backdropSupport;
    private readonly AcrylicBrush _sidebarPaneBrush;
    private readonly IAppRestarter _restarter;
    private readonly FrameNavigationService _navigation;
    private readonly SubclassProc _subclassProc;
    private readonly nint _hwnd;
    private readonly HighContrastWatcher _highContrast;
    private bool _refreshingAccent;
    private bool _accentRefreshPending;
    private NavigationTarget _currentTarget = NavigationTarget.Home;
    private SplitView? _paneSplitView;
    private bool _paneVisuallyOpen;
    private bool _sidebarMaskFading;
    private BackgroundKind _appliedBackground;
    private int _backgroundApplyVersion;

    internal MainWindow(
        IThemeSettings themeSettings,
        ISystemFontCatalog fontCatalog,
        INotificationService notifications,
        FrameNavigationService navigation,
        IFilePickerService filePicker,
        HighContrastWatcher highContrast,
        IBackdropSupport backdropSupport,
        IAppRestarter restarter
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

        InitializeComponent();
        Title = "StarCrew Launcher";
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "icon.ico"));
        if (backdropSupport.IsMicaSupported)
        {
            SystemBackdrop = new MicaBackdrop();
        }

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
        AppWindow.TitleBar.ButtonBackgroundColor = Colors.Transparent;
        AppWindow.TitleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
        UpdateTitleBarDragMargin();

        _themeSettings = themeSettings;
        _backdropSupport = backdropSupport;
        _highContrast = highContrast;
        _sidebarPaneBrush = (AcrylicBrush)Application.Current.Resources["SidebarPaneBrush"];

        if (_themeSettings.Background == BackgroundKind.Mica && !_backdropSupport.IsMicaSupported)
        {
            _themeSettings.Background = BackgroundKind.Image;
        }
        if (
            _themeSettings.Background == BackgroundKind.Image
            && _themeSettings.UseCustomBackgroundImage
            && _themeSettings.BackgroundImagePath is { } backgroundPath
            && !File.Exists(backgroundPath)
        )
        {
            if (_backdropSupport.IsMicaSupported)
            {
                _themeSettings.Background = BackgroundKind.Mica;
            }
            else
            {
                _themeSettings.UseCustomBackgroundImage = false;
            }
        }

        _themeSettings.ThemeChanged += OnThemeChanged;
        _themeSettings.AccentColorsChanged += OnAccentColorsChanged;
        _themeSettings.ScrimTintOpacityChanged += OnScrimTintOpacityChanged;
        _themeSettings.SidebarMaskChanged += OnSidebarMaskChanged;
        _themeSettings.SidebarMaskTightToWindowChanged += OnSidebarMaskChanged;
        NavView.RegisterPropertyChangedCallback(
            NavigationView.IsPaneOpenProperty,
            OnSidebarMaskPaneStateChanged
        );
        ApplyTheme(_themeSettings.Theme);
        ApplyScrimTint();
        ApplySidebarMask();
        ApplyBackground();

        _fontCatalog = fontCatalog;
        string? displayFont = _themeSettings.DisplayFont;
        if (
            displayFont is not null
            && !fontCatalog
                .GetFonts()
                .Any(font =>
                    string.Equals(font.FamilyName, displayFont, StringComparison.OrdinalIgnoreCase)
                )
        )
        {
            _themeSettings.DisplayFont = null;
        }

        _themeSettings.DisplayFontChanged += OnDisplayFontChanged;
        ApplyDisplayFont();
        _highContrast.Changed += OnHighContrastChanged;
        if (Content is FrameworkElement accentRoot)
        {
            accentRoot.ActualThemeChanged += OnActualThemeChanged;
        }

        ApplyAccentColors(refreshThemeResources: false);

        _hwnd = WindowNative.GetWindowHandle(this);
        filePicker.AttachHostWindow(_hwnd);

        _navigation = navigation;
        _navigation.AttachMainFrame(ContentFrame);
        _navigation.MainFrameNavigated += SyncNavSelection;
        _navigation.MainFrameNavigated += OnMainFrameNavigated;

        notifications.Requested += OnNotificationRequested;
        _restarter = restarter;
        _restarter.RestartRequiredChanged += OnRestartRequiredChanged;
        _restarter.RefreshRestartRequired();
        UpdateRestartBar();

        PlaceWindow();
        _subclassProc = WndSubclassProc;
        SetWindowSubclass(_hwnd, _subclassProc, 0, 0);

        ScrimLayer.OpacityTransition = new ScalarTransition
        {
            Duration = TimeSpan.FromMilliseconds(150),
        };

        Activated += OnFirstActivated;
        ToastBar.RegisterPropertyChangedCallback(InfoBar.IsOpenProperty, OnToastIsOpenChanged);
        RestartBar.RegisterPropertyChangedCallback(
            InfoBar.IsOpenProperty,
            OnRestartBarIsOpenChanged
        );
        AttachInputUnfocus();
    }

    private void AttachInputUnfocus()
    {
        if (Content is UIElement root)
        {
            root.AddHandler(
                UIElement.PointerPressedEvent,
                new PointerEventHandler(Root_PointerPressed),
                true
            );
            root.AddHandler(
                UIElement.PointerReleasedEvent,
                new PointerEventHandler(Root_PointerReleased),
                true
            );
            root.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler(Root_KeyDown), true);
        }
    }

    private void Root_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        _ = sender;
        if (e.Key != VirtualKey.Escape || e.OriginalSource is not (TextBox or PasswordBox))
        {
            return;
        }

        e.Handled = true;
        Defocus();
    }

    private void Root_PointerPressed(object sender, PointerRoutedEventArgs e) =>
        TryDefocusFromPointer(sender, e.OriginalSource);

    private void Root_PointerReleased(object sender, PointerRoutedEventArgs e) =>
        TryDefocusFromPointer(sender, e.OriginalSource);

    private void TryDefocusFromPointer(object sender, object? source)
    {
        if (
            (sender as UIElement)?.XamlRoot is not { } xamlRoot
            || FocusManager.GetFocusedElement(xamlRoot) is not Control focused
            || focused is not (TextBox or PasswordBox)
        )
        {
            return;
        }

        for (
            DependencyObject? node = source as DependencyObject;
            node is not null;
            node = VisualTreeHelper.GetParent(node)
        )
        {
            if (node == focused)
            {
                return;
            }
        }

        Defocus();
    }

    private void Defocus()
    {
        Content?.Focus(FocusState.Pointer);
    }

    private void OnThemeChanged(object? sender, AppTheme theme)
    {
        ApplyTheme(theme);
        ApplyAccentColors(refreshThemeResources: true);
    }

    private void OnScrimTintOpacityChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ApplyScrimTint();
    }

    private void OnSidebarMaskChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ApplySidebarMask();
    }

    private void OnSidebarMaskPaneStateChanged(DependencyObject sender, DependencyProperty dp)
    {
        _ = sender;
        _ = dp;
        if (_paneSplitView is null)
        {
            _paneVisuallyOpen = NavView.IsPaneOpen;
        }

        ApplySidebarMask();
    }

    private void OnPaneBackgroundChanged(DependencyObject sender, DependencyProperty dp)
    {
        _ = dp;
        bool wasOpen = _paneVisuallyOpen;
        _paneVisuallyOpen =
            ((SplitView)sender).PaneBackground is not (null or SolidColorBrush { Color.A: 0 });
        if (wasOpen && !_paneVisuallyOpen && !_themeSettings.SidebarMask)
        {
            _sidebarMaskFading = true;
            SidebarMaskLayer.Visibility = Visibility.Visible;
            SidebarMaskLayer.Opacity = 1;
            SidebarMaskExitStoryboard.Begin();
        }

        ApplySidebarMask();
    }

    private void OnPaneClosed(SplitView sender, object args)
    {
        _ = sender;
        _ = args;
        _paneVisuallyOpen = false;
        ApplySidebarMask();
    }

    private void ApplySidebarMask()
    {
        if (_paneVisuallyOpen)
        {
            _sidebarMaskFading = false;
            SidebarMaskExitStoryboard.Stop();
            SidebarMaskLayer.Visibility = Visibility.Collapsed;
            SidebarMaskLayer.Opacity = 1;
        }
        else if (_themeSettings.SidebarMask)
        {
            _sidebarMaskFading = false;
            SidebarMaskExitStoryboard.Stop();
            SidebarMaskLayer.Visibility = Visibility.Visible;
            SidebarMaskLayer.Opacity = 1;
        }
        else if (!_sidebarMaskFading)
        {
            SidebarMaskExitStoryboard.Stop();
            SidebarMaskLayer.Visibility = Visibility.Collapsed;
            SidebarMaskLayer.Opacity = 1;
        }

        SidebarMaskLayer.BorderThickness = _themeSettings.SidebarMaskTightToWindow
            ? new Thickness(0, 0, 2, 0)
            : new Thickness(2);
        SidebarMaskLayer.CornerRadius = _themeSettings.SidebarMaskTightToWindow
            ? new CornerRadius(0, 8, 8, 0)
            : new CornerRadius(8);
        ApplySidebarPaneBrush();
    }

    private void SidebarMaskExitStoryboard_Completed(object sender, object e)
    {
        _ = sender;
        _ = e;
        _sidebarMaskFading = false;
        SidebarMaskLayer.Visibility = Visibility.Collapsed;
        SidebarMaskLayer.Opacity = 1;
    }

    private void ApplySidebarPaneBrush()
    {
        bool light = Content is FrameworkElement { ActualTheme: ElementTheme.Light };
        if (_highContrast.IsEnabled)
        {
            Windows.UI.Color window = light ? SolidBackgroundLight : SolidBackgroundDark;
            SetSidebarPaneBrush(window, window, 1, 1);
            return;
        }

        SetSidebarPaneBrush(
            light ? SidebarMaskTintLight : SidebarMaskTintDark,
            light ? SidebarMaskFallbackLight : SidebarMaskFallbackDark,
            0,
            light ? 0.9 : 0.5
        );
    }

    private void SetSidebarPaneBrush(
        Windows.UI.Color tint,
        Windows.UI.Color fallback,
        double tintOpacity,
        double luminosity
    )
    {
        _sidebarPaneBrush.TintColor = tint;
        _sidebarPaneBrush.FallbackColor = fallback;
        _sidebarPaneBrush.TintOpacity = tintOpacity;
        _sidebarPaneBrush.TintLuminosityOpacity = luminosity;
    }

    private void ApplyScrimTint()
    {
        Windows.UI.Color tint = Content is FrameworkElement { ActualTheme: ElementTheme.Light }
            ? ScrimTintLight
            : ScrimTintDark;
        ScrimBrush.TintColor = tint;
        ScrimBrush.FallbackColor = tint;
        ScrimBrush.TintOpacity = _themeSettings.ScrimTintOpacity;
    }

    private void ApplyBackground()
    {
        int version = ++_backgroundApplyVersion;
        BackgroundKind background = _themeSettings.Background;
        _appliedBackground = background;

        bool solid = background == BackgroundKind.SolidColor;
        SolidBackgroundLayer.Visibility = solid ? Visibility.Visible : Visibility.Collapsed;
        BackgroundImage.Visibility =
            background == BackgroundKind.Image ? Visibility.Visible : Visibility.Collapsed;

        if (solid)
        {
            ApplySolidBackgroundColor();
        }
        else
        {
            CustomSolidBackgroundLayer.Visibility = Visibility.Collapsed;
        }

        if (background == BackgroundKind.Image)
        {
            _ = ApplyBackgroundImageAsync(version);
        }

        UpdateScrimLayer(animate: false);
    }

    private void ApplySolidBackgroundColor()
    {
        string? color = _themeSettings.SolidBackgroundFollowsTheme
            ? null
            : _themeSettings.SolidBackgroundColor;
        if (color is not null && AccentPalette.TryParse(color, out AccentRgb rgb))
        {
            CustomSolidBackgroundLayer.Background = new SolidColorBrush(ToColor(rgb));
            CustomSolidBackgroundLayer.Visibility = Visibility.Visible;
            return;
        }

        CustomSolidBackgroundLayer.Visibility = Visibility.Collapsed;
        ElementTheme actualTheme = Content is FrameworkElement root
            ? root.ActualTheme
            : ElementTheme.Dark;
        SolidBackgroundLayer.Background = new SolidColorBrush(
            actualTheme == ElementTheme.Light ? SolidBackgroundLight : SolidBackgroundDark
        );
    }

    private async Task ApplyBackgroundImageAsync(int version)
    {
        string? customPath = _themeSettings.UseCustomBackgroundImage
            ? _themeSettings.BackgroundImagePath
            : null;
        if (customPath is null)
        {
            BackgroundImage.Source = CreateBuiltInBackgroundSource();
            return;
        }

        try
        {
            using FileStream stream = File.OpenRead(customPath);
            BitmapImage bitmap = new();
            await bitmap.SetSourceAsync(stream.AsRandomAccessStream());
            if (
                version == _backgroundApplyVersion
                && _themeSettings.Background == BackgroundKind.Image
            )
            {
                BackgroundImage.Source = bitmap;
            }
        }
        catch (Exception ex)
        {
            Serilog.Log.Warning(ex, "背景图片加载失败：{Path}", customPath);
            if (version != _backgroundApplyVersion)
            {
                return;
            }

            if (_backdropSupport.IsMicaSupported)
            {
                _themeSettings.Background = BackgroundKind.Mica;
                ApplyBackground();
            }
            else
            {
                _themeSettings.UseCustomBackgroundImage = false;
                BackgroundImage.Source = CreateBuiltInBackgroundSource();
            }
        }
    }

    private BitmapImage CreateBuiltInBackgroundSource() =>
        new(
            new Uri(
                BuiltInBackgroundCatalog.Resolve(_themeSettings.BuiltInBackgroundId).ImageSource
            )
        );

    private void UpdateScrimLayer(bool animate = true)
    {
        double opacity =
            _appliedBackground == BackgroundKind.Image && _currentTarget != NavigationTarget.Home
                ? 1
                : 0;

        if (animate)
        {
            ScrimLayer.Opacity = opacity;
            return;
        }

        ScalarTransition? transition = ScrimLayer.OpacityTransition;
        ScrimLayer.OpacityTransition = null;
        ScrimLayer.Opacity = opacity;
        ScrimLayer.OpacityTransition = transition;
    }

    private void OnNotificationRequested(object? sender, NotificationMessage message) =>
        ShowToast(
            message.Title,
            message.Message,
            message.Severity switch
            {
                NotificationSeverity.Success => InfoBarSeverity.Success,
                NotificationSeverity.Warning => InfoBarSeverity.Warning,
                NotificationSeverity.Error => InfoBarSeverity.Error,
                _ => InfoBarSeverity.Informational,
            },
            message.Action
        );

    private void OnRestartRequiredChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        UpdateRestartBar();
    }

    private void UpdateRestartBar() => RestartBar.IsOpen = _restarter.IsRestartRequired;

    private void OnRestartBarIsOpenChanged(DependencyObject sender, DependencyProperty dp)
    {
        if (sender.GetValue(dp) is true && !_isRestartBarExitAnimating)
        {
            RestartBarExitStoryboard.Stop();
            RestartBarEnterStoryboard.Begin();
        }
    }

    private bool _isRestartBarExitAnimating;

    private void RestartBar_Closing(InfoBar sender, InfoBarClosingEventArgs args)
    {
        _ = sender;
        if (_isRestartBarExitAnimating)
        {
            _isRestartBarExitAnimating = false;
            return;
        }

        args.Cancel = true;
        _isRestartBarExitAnimating = true;
        RestartBarEnterStoryboard.Stop();
        RestartBarExitStoryboard.Begin();
    }

    private void RestartBarExitStoryboard_Completed(object sender, object e)
    {
        _ = sender;
        _ = e;
        if (_restarter.IsRestartRequired)
        {
            _isRestartBarExitAnimating = false;
            RestartBarEnterStoryboard.Begin();
            return;
        }

        RestartBar.IsOpen = false;
    }

    private void RestartBar_RestartClick(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        _restarter.Restart();
    }

    private void OnFirstActivated(object sender, WindowActivatedEventArgs args)
    {
        Activated -= OnFirstActivated;
        PlaceWindow();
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

    private void UpdateTitleBarDragMargin() =>
        AppTitleBar.Margin = new Thickness(NavView.CompactPaneLength, 0, 0, 0);

    private void OnMainFrameNavigated(NavigationTarget target)
    {
        _currentTarget = target;
        UpdateScrimLayer();
        SyncBackButton();
    }

    private void SyncBackButton() => NavView.IsBackEnabled = _navigation.CanGoBack;

    private bool _initialNavigated;

    private void NavView_Loaded(object sender, RoutedEventArgs e)
    {
        _initialNavigated = true;
        _navigation.NavigateTo(NavigationTarget.Home, new SuppressNavigationTransitionInfo());
        if (FindDescendant<SplitView>(NavView) is { } splitView)
        {
            _paneSplitView = splitView;
            splitView.PaneClosed += OnPaneClosed;
            splitView.RegisterPropertyChangedCallback(
                SplitView.PaneBackgroundProperty,
                OnPaneBackgroundChanged
            );
        }
    }

    private static T? FindDescendant<T>(DependencyObject root)
        where T : DependencyObject
    {
        int count = VisualTreeHelper.GetChildrenCount(root);
        for (int index = 0; index < count; index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(root, index);
            if (child is T match)
            {
                return match;
            }

            if (FindDescendant<T>(child) is { } nested)
            {
                return nested;
            }
        }

        return null;
    }

    private void NavView_SelectionChanged(
        NavigationView sender,
        NavigationViewSelectionChangedEventArgs args
    )
    {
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

    private void SyncNavSelection(NavigationTarget target)
    {
        if (target == NavigationTarget.Settings)
        {
            NavView.SelectedItem = NavView.SettingsItem;
            return;
        }

        if (target == NavigationTarget.Install)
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

    private void ApplyTheme(AppTheme theme)
    {
        if (Content is FrameworkElement root)
        {
            root.RequestedTheme = theme switch
            {
                AppTheme.Light => ElementTheme.Light,
                AppTheme.Dark => ElementTheme.Dark,
                _ => ElementTheme.Default,
            };
        }
    }

    private void OnDisplayFontChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ApplyDisplayFont();
        RefreshThemeResources();
    }

    private void ApplyDisplayFont()
    {
        string? name = _themeSettings.DisplayFont;
        FontFamily family = name is null ? FontFamily.XamlAutoFontFamily : new FontFamily(name);
        Application.Current.Resources["AppDisplayFontFamily"] = family;
        if (name is null)
        {
            Application.Current.Resources.Remove("ContentControlThemeFontFamily");
        }
        else
        {
            Application.Current.Resources["ContentControlThemeFontFamily"] = family;
        }

        if (Content is FrameworkElement root)
        {
            ApplyFontToTree(root, family);
        }
    }

    private static void ApplyFontToTree(DependencyObject node, FontFamily family)
    {
        if (node is IconElement)
        {
            return;
        }

        switch (node)
        {
            case TextBlock textBlock:
                if (!IsIconFont(textBlock.FontFamily))
                {
                    textBlock.FontFamily = family;
                }

                break;
            case Control control:
                if (!IsIconFont(control.FontFamily))
                {
                    control.FontFamily = family;
                }

                break;
            case ContentPresenter presenter:
                if (!IsIconFont(presenter.FontFamily))
                {
                    presenter.FontFamily = family;
                }

                break;
            case RichTextBlock richTextBlock:
                if (!IsIconFont(richTextBlock.FontFamily))
                {
                    richTextBlock.FontFamily = family;
                }

                break;
        }

        int count = VisualTreeHelper.GetChildrenCount(node);
        for (int index = 0; index < count; index++)
        {
            ApplyFontToTree(VisualTreeHelper.GetChild(node, index), family);
        }
    }

    private static bool IsIconFont(FontFamily? fontFamily) =>
        fontFamily?.Source is { } source
        && (
            source.Contains("Segoe Fluent Icons", StringComparison.OrdinalIgnoreCase)
            || source.Contains("Segoe MDL2 Assets", StringComparison.OrdinalIgnoreCase)
        );

    private void OnAccentColorsChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ApplyAccentColors(refreshThemeResources: true);
    }

    private void OnActualThemeChanged(FrameworkElement sender, object args)
    {
        _ = sender;
        _ = args;
        ApplyScrimTint();
        ApplySidebarMask();
        if (_refreshingAccent)
        {
            return;
        }

        ApplyAccentColors(refreshThemeResources: false);
        if (_appliedBackground == BackgroundKind.SolidColor)
        {
            ApplySolidBackgroundColor();
        }
    }

    private void OnHighContrastChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ApplySidebarMask();
        ApplyAccentColors(refreshThemeResources: false);
    }

    private void ApplyAccentColors(bool refreshThemeResources)
    {
        ResourceDictionary resources = Application.Current.Resources;
        string? custom = null;
        if (!_highContrast.IsEnabled && Content is FrameworkElement root)
        {
            custom =
                root.ActualTheme == ElementTheme.Dark
                    ? _themeSettings.DarkAccentColor
                    : _themeSettings.LightAccentColor;
        }

        if (custom is null)
        {
            foreach (string key in AccentResourceKeys)
            {
                resources.Remove(key);
            }
        }
        else
        {
            AccentShades shades = AccentPalette.Derive(custom);
            resources["SystemAccentColor"] = ToColor(shades.Base);
            resources["SystemAccentColorLight1"] = ToColor(shades.Light1);
            resources["SystemAccentColorLight2"] = ToColor(shades.Light2);
            resources["SystemAccentColorLight3"] = ToColor(shades.Light3);
            resources["SystemAccentColorDark1"] = ToColor(shades.Dark1);
            resources["SystemAccentColorDark2"] = ToColor(shades.Dark2);
            resources["SystemAccentColorDark3"] = ToColor(shades.Dark3);
        }

        if (refreshThemeResources)
        {
            QueueAccentRefresh();
        }
    }

    private void QueueAccentRefresh()
    {
        if (_accentRefreshPending)
        {
            return;
        }

        _accentRefreshPending = true;
        DispatcherQueue.TryEnqueue(() =>
        {
            _accentRefreshPending = false;
            RefreshThemeResources();
        });
    }

    private void RefreshThemeResources()
    {
        if (Content is not FrameworkElement root)
        {
            return;
        }

        ElementTheme requested = root.RequestedTheme;
        _refreshingAccent = true;
        try
        {
            root.RequestedTheme =
                requested == ElementTheme.Light ? ElementTheme.Dark : ElementTheme.Light;
            root.RequestedTheme = requested;
        }
        finally
        {
            _refreshingAccent = false;
        }
    }

    private static Windows.UI.Color ToColor(AccentRgb rgb) =>
        Windows.UI.Color.FromArgb(255, rgb.R, rgb.G, rgb.B);

    private void PlaceWindow()
    {
        double scale = GetDpiForWindow(_hwnd) / 96.0;
        RectInt32 work = DisplayArea
            .GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary)
            .WorkArea;
        double workW = work.Width / scale;
        double workH = work.Height / scale;

        double minW = MinWidthPx / scale;
        double minH = MinHeightPx / scale;

        double defaultW = workW - 240;
        double defaultH = defaultW * 9.0 / 16.0;
        if (defaultH > workH - 120)
        {
            defaultH = workH - 120;
            defaultW = defaultH * 16.0 / 9.0;
        }

        defaultW = Math.Clamp(defaultW, Math.Min(minW, workW), workW);
        defaultH = Math.Clamp(defaultH, Math.Min(minH, workH), workH);

        int widthPhys = (int)(defaultW * scale);
        int heightPhys = (int)(defaultH * scale);
        AppWindow.Resize(new SizeInt32(widthPhys, heightPhys));
        AppWindow.Move(
            new PointInt32(
                work.X + (work.Width - widthPhys) / 2,
                work.Y + (work.Height - heightPhys) / 2
            )
        );
    }

    internal void BringToForeground()
    {
        if (
            AppWindow.Presenter is OverlappedPresenter
            {
                State: OverlappedPresenterState.Minimized
            } presenter
        )
        {
            presenter.Restore();
        }

        Activate();
        SetForegroundWindow(_hwnd);
    }

    private void ShowToast(
        string title,
        string? message,
        InfoBarSeverity severity,
        NotificationAction? action = null,
        int autoCloseSeconds = 4
    )
    {
        Notification notification = new()
        {
            Title = title,
            Message = message ?? string.Empty,
            Severity = severity,
            Duration = TimeSpan.FromSeconds(autoCloseSeconds),
        };

        if (action is not null)
        {
            Button button = new() { Content = action.Label };
            button.Click += (_, _) => action.Callback();
            notification.ActionButton = button;
        }

        ToastQueue.Show(notification);
    }

    private bool _isToastExitAnimating;

    private void OnToastIsOpenChanged(DependencyObject sender, DependencyProperty dp)
    {
        if (sender.GetValue(dp) is true && !_isToastExitAnimating)
        {
            ToastExitStoryboard.Stop();
            ToastEnterStoryboard.Begin();
        }
    }

    private void ToastBar_Closing(InfoBar sender, InfoBarClosingEventArgs args)
    {
        if (_isToastExitAnimating)
        {
            _isToastExitAnimating = false;
            return;
        }

        args.Cancel = true;
        _isToastExitAnimating = true;
        ToastEnterStoryboard.Stop();
        ToastExitStoryboard.Begin();
    }

    private void ToastExitStoryboard_Completed(object sender, object e) => ToastBar.IsOpen = false;

    private delegate nint SubclassProc(
        nint hWnd,
        uint uMsg,
        nint wParam,
        nint lParam,
        nuint uIdSubclass,
        nuint dwRefData
    );

    [LibraryImport("comctl32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowSubclass(
        nint hWnd,
        SubclassProc pfnSubclass,
        nuint uIdSubclass,
        nuint dwRefData
    );

    [LibraryImport("comctl32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint DefSubclassProc(nint hWnd, uint uMsg, nint wParam, nint lParam);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial uint GetDpiForWindow(nint hWnd);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetForegroundWindow(nint hWnd);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo
    {
        public NativePoint Reserved;
        public NativePoint MaxSize;
        public NativePoint MaxPosition;
        public NativePoint MinTrackSize;
        public NativePoint MaxTrackSize;
    }

    private const uint WM_GETMINMAXINFO = 0x24;
    private const uint WM_THEMECHANGED = 0x031A;

    private nint WndSubclassProc(
        nint hWnd,
        uint uMsg,
        nint wParam,
        nint lParam,
        nuint uIdSubclass,
        nuint dwRefData
    )
    {
        if (uMsg == WM_GETMINMAXINFO)
        {
            MinMaxInfo mmi = Marshal.PtrToStructure<MinMaxInfo>(lParam);
            mmi.MinTrackSize = new NativePoint { X = MinWidthPx, Y = MinHeightPx };
            Marshal.StructureToPtr(mmi, lParam, false);
            return nint.Zero;
        }

        if (uMsg == WM_THEMECHANGED)
        {
            _highContrast.NotifyThemeChanged();
        }

        return DefSubclassProc(hWnd, uMsg, wParam, lParam);
    }
}
