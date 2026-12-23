using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using StarportAlliance.StarCrewLauncher.Platform;
using StarportAlliance.StarCrewLauncher.Shared.Abstractions;
using StarportAlliance.StarCrewLauncher.Shared.Models;
using StarportAlliance.StarCrewLauncher.Shared.Theme;

namespace StarportAlliance.StarCrewLauncher.Shell;

internal sealed class BackgroundApplier
{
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
    private static readonly Windows.UI.Color SidebarDefaultTintLight = Windows.UI.Color.FromArgb(
        255,
        252,
        252,
        252
    );
    private static readonly Windows.UI.Color SidebarDefaultTintDark = Windows.UI.Color.FromArgb(
        255,
        44,
        44,
        44
    );
    private static readonly Windows.UI.Color SidebarDefaultFallbackLight =
        Windows.UI.Color.FromArgb(255, 249, 249, 249);
    private static readonly Windows.UI.Color SidebarDefaultFallbackDark = Windows.UI.Color.FromArgb(
        255,
        44,
        44,
        44
    );

    private readonly FrameworkElement _root;
    private readonly ThemeSettings _settings;
    private readonly IBackdropSupport _backdropSupport;
    private readonly HighContrastWatcher _highContrast;
    private readonly Border _solidBackgroundLayer;
    private readonly Border _customSolidBackgroundLayer;
    private readonly Image _backgroundImage;
    private readonly Border _scrimLayer;
    private readonly AcrylicBrush _scrimBrush;
    private readonly Border _sidebarMaskLayer;
    private readonly NavigationView _navigationView;
    private readonly Storyboard _sidebarMaskExitStoryboard;
    private readonly AcrylicBrush _sidebarPaneBrush;
    private readonly ILogger<BackgroundApplier> _logger;
    private SplitView? _paneSplitView;
    private long _paneBackgroundCallbackToken;
    private long _paneOpenCallbackToken;
    private bool _paneVisuallyOpen;
    private bool _sidebarMaskFading;
    private BackgroundKind _appliedBackground;
    private int _backgroundApplyVersion;
    private NavigationTarget _currentTarget = NavigationTarget.Home;

    internal bool IsCurrentBackgroundSettled { get; private set; }

    internal event EventHandler? BackgroundSettled;

    internal BackgroundApplier(
        FrameworkElement root,
        ThemeSettings settings,
        IBackdropSupport backdropSupport,
        HighContrastWatcher highContrast,
        Border solidBackgroundLayer,
        Border customSolidBackgroundLayer,
        Image backgroundImage,
        Border scrimLayer,
        AcrylicBrush scrimBrush,
        Border sidebarMaskLayer,
        NavigationView navigationView,
        Storyboard sidebarMaskExitStoryboard,
        AcrylicBrush sidebarPaneBrush,
        ILogger<BackgroundApplier> logger
    )
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(backdropSupport);
        ArgumentNullException.ThrowIfNull(highContrast);
        ArgumentNullException.ThrowIfNull(solidBackgroundLayer);
        ArgumentNullException.ThrowIfNull(customSolidBackgroundLayer);
        ArgumentNullException.ThrowIfNull(backgroundImage);
        ArgumentNullException.ThrowIfNull(scrimLayer);
        ArgumentNullException.ThrowIfNull(scrimBrush);
        ArgumentNullException.ThrowIfNull(sidebarMaskLayer);
        ArgumentNullException.ThrowIfNull(navigationView);
        ArgumentNullException.ThrowIfNull(sidebarMaskExitStoryboard);
        ArgumentNullException.ThrowIfNull(sidebarPaneBrush);
        ArgumentNullException.ThrowIfNull(logger);
        _root = root;
        _settings = settings;
        _backdropSupport = backdropSupport;
        _highContrast = highContrast;
        _solidBackgroundLayer = solidBackgroundLayer;
        _customSolidBackgroundLayer = customSolidBackgroundLayer;
        _backgroundImage = backgroundImage;
        _scrimLayer = scrimLayer;
        _scrimBrush = scrimBrush;
        _sidebarMaskLayer = sidebarMaskLayer;
        _navigationView = navigationView;
        _sidebarMaskExitStoryboard = sidebarMaskExitStoryboard;
        _sidebarPaneBrush = sidebarPaneBrush;
        _logger = logger;

        _scrimLayer.OpacityTransition = new ScalarTransition
        {
            Duration = TimeSpan.FromMilliseconds(150),
        };
        _sidebarMaskExitStoryboard.Completed += SidebarMaskExitStoryboard_Completed;
        _settings.ScrimTintOpacityChanged += OnScrimTintOpacityChanged;
        _settings.SidebarMaskChanged += OnSidebarMaskChanged;
        _settings.SidebarMaskTightToWindowChanged += OnSidebarMaskChanged;
        _settings.SidebarTunedAcrylicChanged += OnSidebarTunedAcrylicChanged;
        _paneOpenCallbackToken = _navigationView.RegisterPropertyChangedCallback(
            NavigationView.IsPaneOpenProperty,
            OnSidebarMaskPaneStateChanged
        );
        _root.ActualThemeChanged += OnActualThemeChanged;
        _highContrast.Changed += OnHighContrastChanged;
    }

    internal void Apply()
    {
        if (_settings.Background == BackgroundKind.Mica && !_backdropSupport.IsMicaSupported)
        {
            _settings.Background = BackgroundKind.SolidColor;
        }

        if (
            _settings.Background == BackgroundKind.Image
            && _settings.UseCustomBackgroundImage
            && _settings.BackgroundImagePath is { } backgroundPath
            && !File.Exists(backgroundPath)
        )
        {
            if (_backdropSupport.IsMicaSupported)
            {
                _settings.Background = BackgroundKind.Mica;
            }
            else
            {
                _settings.UseCustomBackgroundImage = false;
            }
        }

        ApplySidebarMask();
        ApplyScrimTint();
        ApplyBackground();
    }

    internal void AttachNavigationView()
    {
        _paneSplitView = FindDescendant<SplitView>(_navigationView);
        if (_paneSplitView is null)
        {
            return;
        }

        _paneBackgroundCallbackToken = _paneSplitView.RegisterPropertyChangedCallback(
            SplitView.PaneBackgroundProperty,
            OnPaneBackgroundChanged
        );
        _paneSplitView.PaneClosed += OnPaneClosed;
    }

    internal void SetCurrentTarget(NavigationTarget target)
    {
        _currentTarget = target;
        UpdateScrimLayer();
    }

    internal void Detach()
    {
        _sidebarMaskExitStoryboard.Completed -= SidebarMaskExitStoryboard_Completed;
        _settings.ScrimTintOpacityChanged -= OnScrimTintOpacityChanged;
        _settings.SidebarMaskChanged -= OnSidebarMaskChanged;
        _settings.SidebarMaskTightToWindowChanged -= OnSidebarMaskChanged;
        _settings.SidebarTunedAcrylicChanged -= OnSidebarTunedAcrylicChanged;
        _root.ActualThemeChanged -= OnActualThemeChanged;
        _highContrast.Changed -= OnHighContrastChanged;
        if (_paneOpenCallbackToken != 0)
        {
            _navigationView.UnregisterPropertyChangedCallback(
                NavigationView.IsPaneOpenProperty,
                _paneOpenCallbackToken
            );
        }

        if (_paneSplitView is not null)
        {
            _paneSplitView.PaneClosed -= OnPaneClosed;
            if (_paneBackgroundCallbackToken != 0)
            {
                _paneSplitView.UnregisterPropertyChangedCallback(
                    SplitView.PaneBackgroundProperty,
                    _paneBackgroundCallbackToken
                );
            }
        }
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

    private void OnSidebarTunedAcrylicChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        ApplySidebarPaneBrush();
    }

    private void OnSidebarMaskPaneStateChanged(DependencyObject sender, DependencyProperty property)
    {
        _ = sender;
        _ = property;
        if (_paneSplitView is null)
        {
            _paneVisuallyOpen = _navigationView.IsPaneOpen;
        }

        ApplySidebarMask();
    }

    private void OnPaneBackgroundChanged(DependencyObject sender, DependencyProperty property)
    {
        _ = property;
        bool wasOpen = _paneVisuallyOpen;
        _paneVisuallyOpen =
            ((SplitView)sender).PaneBackground is not (null or SolidColorBrush { Color.A: 0 });
        if (wasOpen && !_paneVisuallyOpen && !_settings.SidebarMask)
        {
            _sidebarMaskFading = true;
            _sidebarMaskLayer.Visibility = Visibility.Visible;
            _sidebarMaskLayer.Opacity = 1;
            _sidebarMaskExitStoryboard.Begin();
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
            _sidebarMaskExitStoryboard.Stop();
            _sidebarMaskLayer.Visibility = Visibility.Collapsed;
            _sidebarMaskLayer.Opacity = 1;
        }
        else if (_settings.SidebarMask)
        {
            _sidebarMaskFading = false;
            _sidebarMaskExitStoryboard.Stop();
            _sidebarMaskLayer.Visibility = Visibility.Visible;
            _sidebarMaskLayer.Opacity = 1;
        }
        else if (!_sidebarMaskFading)
        {
            _sidebarMaskExitStoryboard.Stop();
            _sidebarMaskLayer.Visibility = Visibility.Collapsed;
            _sidebarMaskLayer.Opacity = 1;
        }

        _sidebarMaskLayer.BorderThickness = _settings.SidebarMaskTightToWindow
            ? new Thickness(0, 0, 2, 0)
            : new Thickness(2);
        _sidebarMaskLayer.CornerRadius = _settings.SidebarMaskTightToWindow
            ? new CornerRadius(0, 8, 8, 0)
            : new CornerRadius(8);
        ApplySidebarPaneBrush();
    }

    private void SidebarMaskExitStoryboard_Completed(object? sender, object e)
    {
        _ = sender;
        _ = e;
        _sidebarMaskFading = false;
        _sidebarMaskLayer.Visibility = Visibility.Collapsed;
        _sidebarMaskLayer.Opacity = 1;
    }

    private void ApplySidebarPaneBrush()
    {
        bool light = _root.ActualTheme == ElementTheme.Light;
        if (_highContrast.IsEnabled)
        {
            Windows.UI.Color window = light ? SolidBackgroundLight : SolidBackgroundDark;
            SetSidebarPaneBrush(window, window, 1, 1);
            return;
        }

        if (_settings.SidebarTunedAcrylic)
        {
            SetSidebarPaneBrush(
                light ? SidebarMaskTintLight : SidebarMaskTintDark,
                light ? SidebarMaskFallbackLight : SidebarMaskFallbackDark,
                0,
                light ? 0.9 : 0.5
            );
            return;
        }

        SetSidebarPaneBrush(
            light ? SidebarDefaultTintLight : SidebarDefaultTintDark,
            light ? SidebarDefaultFallbackLight : SidebarDefaultFallbackDark,
            light ? 0 : 0.15,
            light ? 0.85 : 0.96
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
        Windows.UI.Color tint =
            _root.ActualTheme == ElementTheme.Light ? ScrimTintLight : ScrimTintDark;
        _scrimBrush.TintColor = tint;
        _scrimBrush.FallbackColor = tint;
        _scrimBrush.TintOpacity = _settings.ScrimTintOpacity;
    }

    private void ApplyBackground()
    {
        int version = ++_backgroundApplyVersion;
        BackgroundKind background = _settings.Background;
        _appliedBackground = background;
        IsCurrentBackgroundSettled = false;

        bool solid = background == BackgroundKind.SolidColor;
        _solidBackgroundLayer.Visibility = solid ? Visibility.Visible : Visibility.Collapsed;
        _backgroundImage.Visibility =
            background == BackgroundKind.Image ? Visibility.Visible : Visibility.Collapsed;

        if (solid)
        {
            ApplySolidBackgroundColor();
        }
        else
        {
            _customSolidBackgroundLayer.Visibility = Visibility.Collapsed;
        }

        UpdateScrimLayer(animate: false);
        if (background == BackgroundKind.Image)
        {
            _ = ApplyBackgroundImageAsync(version);
            return;
        }

        MarkBackgroundSettled(version);
    }

    private void ApplySolidBackgroundColor()
    {
        string? color = _settings.SolidBackgroundFollowsTheme
            ? null
            : _settings.SolidBackgroundColor;
        if (color is not null && AccentPalette.TryParse(color, out AccentRgb rgb))
        {
            _customSolidBackgroundLayer.Background = new SolidColorBrush(ToColor(rgb));
            _customSolidBackgroundLayer.Visibility = Visibility.Visible;
            return;
        }

        _customSolidBackgroundLayer.Visibility = Visibility.Collapsed;
        ElementTheme actualTheme = _root.ActualTheme;
        _solidBackgroundLayer.Background = new SolidColorBrush(
            actualTheme == ElementTheme.Light ? SolidBackgroundLight : SolidBackgroundDark
        );
    }

    private async Task ApplyBackgroundImageAsync(int version)
    {
        string? customPath = _settings.UseCustomBackgroundImage
            ? _settings.BackgroundImagePath
            : null;
        if (customPath is null)
        {
            _backgroundImage.Source = CreateBuiltInBackgroundSource();
            return;
        }

        try
        {
            using FileStream stream = File.OpenRead(customPath);
            BitmapImage bitmap = new();
            await bitmap.SetSourceAsync(stream.AsRandomAccessStream());
            if (version == _backgroundApplyVersion && _settings.Background == BackgroundKind.Image)
            {
                _backgroundImage.Source = bitmap;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "背景图片加载失败：{Path}", customPath);
            if (version != _backgroundApplyVersion)
            {
                return;
            }

            if (_backdropSupport.IsMicaSupported)
            {
                _settings.Background = BackgroundKind.Mica;
                ApplyBackground();
            }
            else
            {
                _settings.UseCustomBackgroundImage = false;
                _backgroundImage.Source = CreateBuiltInBackgroundSource();
            }
        }
        finally
        {
            MarkBackgroundSettled(version);
        }
    }

    private void MarkBackgroundSettled(int version)
    {
        if (version != _backgroundApplyVersion || IsCurrentBackgroundSettled)
        {
            return;
        }

        IsCurrentBackgroundSettled = true;
        BackgroundSettled?.Invoke(this, EventArgs.Empty);
    }

    private BitmapImage CreateBuiltInBackgroundSource() =>
        new(new Uri(BuiltInBackgroundCatalog.Resolve(_settings.BuiltInBackgroundId).ImageSource));

    private void UpdateScrimLayer(bool animate = true)
    {
        double opacity =
            _appliedBackground == BackgroundKind.Image && _currentTarget != NavigationTarget.Home
                ? 1
                : 0;

        if (animate)
        {
            _scrimLayer.Opacity = opacity;
            return;
        }

        ScalarTransition? transition = _scrimLayer.OpacityTransition;
        _scrimLayer.OpacityTransition = null;
        _scrimLayer.Opacity = opacity;
        _scrimLayer.OpacityTransition = transition;
    }

    private void OnActualThemeChanged(FrameworkElement sender, object args)
    {
        _ = sender;
        _ = args;
        ApplyScrimTint();
        ApplySidebarMask();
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
    }

    private static T? FindDescendant<T>(DependencyObject node)
        where T : DependencyObject
    {
        int count = VisualTreeHelper.GetChildrenCount(node);
        for (int index = 0; index < count; index++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(node, index);
            if (child is T match)
            {
                return match;
            }

            T? descendant = FindDescendant<T>(child);
            if (descendant is not null)
            {
                return descendant;
            }
        }

        return null;
    }

    private static Windows.UI.Color ToColor(AccentRgb rgb) =>
        Windows.UI.Color.FromArgb(255, rgb.R, rgb.G, rgb.B);
}
