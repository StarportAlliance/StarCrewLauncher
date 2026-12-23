using System.Diagnostics;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Serilog;
using Windows.System;
using Windows.UI.ViewManagement;

namespace StarportAlliance.StarCrewLauncher.Shell;

internal sealed class SplashScreenPresenter
{
    private static readonly TimeSpan MinimumDisplayDuration = TimeSpan.FromSeconds(1.2);

    private readonly Window _window;
    private readonly FrameworkElement _root;
    private readonly Grid _overlay;
    private readonly Image _logo;
    private readonly ScaleTransform _logoScale;
    private readonly Storyboard _exitStoryboard;
    private readonly Storyboard _skipExitStoryboard;
    private readonly BackgroundApplier _backgroundApplier;
    private readonly DispatcherTimer _minimumTimer;
    private readonly Stopwatch _elapsed = new();
    private bool _animationsEnabled;
    private bool _timerStarted;
    private bool _backgroundSettled;
    private bool _skipRequested;
    private bool _usingFallbackLogo;
    private bool _attached;
    private bool _removed;
    private bool _closed;
    private SplashPhase _phase = SplashPhase.Displaying;

    internal SplashScreenPresenter(
        Window window,
        FrameworkElement root,
        Grid overlay,
        Image logo,
        ScaleTransform logoScale,
        Storyboard exitStoryboard,
        Storyboard skipExitStoryboard,
        BackgroundApplier backgroundApplier
    )
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(overlay);
        ArgumentNullException.ThrowIfNull(logo);
        ArgumentNullException.ThrowIfNull(logoScale);
        ArgumentNullException.ThrowIfNull(exitStoryboard);
        ArgumentNullException.ThrowIfNull(skipExitStoryboard);
        ArgumentNullException.ThrowIfNull(backgroundApplier);
        _window = window;
        _root = root;
        _overlay = overlay;
        _logo = logo;
        _logoScale = logoScale;
        _exitStoryboard = exitStoryboard;
        _skipExitStoryboard = skipExitStoryboard;
        _backgroundApplier = backgroundApplier;
        _minimumTimer = new DispatcherTimer { Interval = MinimumDisplayDuration };
    }

    internal event Action<bool>? ExitStarted;

    internal void Attach()
    {
        if (_attached || _closed)
        {
            return;
        }

        _attached = true;
        _animationsEnabled = new UISettings().AnimationsEnabled;
        _overlay.Opacity = 1;
        _overlay.Visibility = Visibility.Visible;
        _overlay.IsHitTestVisible = true;
        _logo.Opacity = 1;
        _logoScale.ScaleX = 1;
        _logoScale.ScaleY = 1;

        _window.Activated += OnWindowActivated;
        _root.AddHandler(UIElement.KeyDownEvent, new KeyEventHandler(Root_KeyDown), true);
        FocusManager.GotFocus += OnFocusManagerGotFocus;
        _overlay.Tapped += OnOverlayTapped;
        _logo.ImageFailed += OnLogoImageFailed;
        _backgroundApplier.BackgroundSettled += OnBackgroundSettled;
        _exitStoryboard.Completed += OnExitStoryboardCompleted;
        _skipExitStoryboard.Completed += OnExitStoryboardCompleted;
        _minimumTimer.Tick += OnMinimumTimerTick;

        _backgroundSettled = _backgroundApplier.IsCurrentBackgroundSettled;
        _logo.Source = new SvgImageSource(new Uri("ms-appx:///Assets/Logo/icon.svg"));
    }

    internal void Detach() => Teardown();

    private bool IsMinimized =>
        _window.AppWindow.Presenter
            is OverlappedPresenter { State: OverlappedPresenterState.Minimized };

    private void OnWindowActivated(object sender, WindowActivatedEventArgs args)
    {
        _ = sender;
        if (args.WindowActivationState == WindowActivationState.Deactivated || _closed || _removed)
        {
            return;
        }

        FocusOverlay();
        if (!_timerStarted)
        {
            _timerStarted = true;
            _elapsed.Start();
            _minimumTimer.Start();
        }

        TryBeginNormalExit();
    }

    private void OnLogoImageFailed(object sender, ExceptionRoutedEventArgs e)
    {
        _ = sender;
        Log.Warning("启动页 Logo 加载失败：{ErrorMessage}", e.ErrorMessage);
        if (_usingFallbackLogo)
        {
            return;
        }

        _usingFallbackLogo = true;
        _logo.Source = new BitmapImage(new Uri("ms-appx:///Assets/Logo/icon.png"));
    }

    private void OnBackgroundSettled(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        _backgroundSettled = true;
        TryBeginNormalExit();
    }

    private void OnMinimumTimerTick(object? sender, object e)
    {
        _ = sender;
        _ = e;
        _minimumTimer.Stop();
        if (_elapsed.Elapsed < MinimumDisplayDuration)
        {
            _minimumTimer.Interval = MinimumDisplayDuration - _elapsed.Elapsed;
            _minimumTimer.Start();
            return;
        }

        TryBeginNormalExit();
    }

    private void TryBeginNormalExit()
    {
        if (
            _phase != SplashPhase.Displaying
            || _closed
            || _removed
            || _skipRequested
            || !_timerStarted
            || IsMinimized
            || _elapsed.Elapsed < MinimumDisplayDuration
            || !_backgroundSettled
        )
        {
            return;
        }

        _phase = SplashPhase.Exiting;
        StopWaiting();
        BeginExit(_animationsEnabled ? _exitStoryboard : null);
    }

    private void RequestSkip()
    {
        if (_closed || _removed || _phase == SplashPhase.Exiting)
        {
            return;
        }

        _skipRequested = true;
        _phase = SplashPhase.Exiting;
        StopWaiting();
        BeginExit(_animationsEnabled ? _skipExitStoryboard : null);
    }

    private void BeginExit(Storyboard? storyboard)
    {
        Action<bool>? exitStarted = ExitStarted;
        ExitStarted = null;
        exitStarted?.Invoke(_animationsEnabled);
        if (_closed || _removed)
        {
            return;
        }

        if (storyboard is not null)
        {
            storyboard.Begin();
            return;
        }

        CompleteRemoval();
    }

    private void StopWaiting()
    {
        _minimumTimer.Stop();
        _overlay.Tapped -= OnOverlayTapped;
        _backgroundApplier.BackgroundSettled -= OnBackgroundSettled;
        _logo.ImageFailed -= OnLogoImageFailed;
    }

    private void OnExitStoryboardCompleted(object? sender, object e)
    {
        _ = sender;
        _ = e;
        CompleteRemoval();
    }

    private void CompleteRemoval()
    {
        if (_removed)
        {
            return;
        }

        _removed = true;
        _overlay.Visibility = Visibility.Collapsed;
        _overlay.IsHitTestVisible = false;
        Teardown();
    }

    private void Teardown()
    {
        if (_closed)
        {
            return;
        }

        StopWaiting();
        _closed = true;
        _window.Activated -= OnWindowActivated;
        _root.RemoveHandler(UIElement.KeyDownEvent, new KeyEventHandler(Root_KeyDown));
        FocusManager.GotFocus -= OnFocusManagerGotFocus;
        _overlay.Tapped -= OnOverlayTapped;
        _logo.ImageFailed -= OnLogoImageFailed;
        _backgroundApplier.BackgroundSettled -= OnBackgroundSettled;
        _exitStoryboard.Completed -= OnExitStoryboardCompleted;
        _skipExitStoryboard.Completed -= OnExitStoryboardCompleted;
        _minimumTimer.Tick -= OnMinimumTimerTick;
        _exitStoryboard.Stop();
        _skipExitStoryboard.Stop();
    }

    private void FocusOverlay()
    {
        if (!_closed && !_removed && _overlay.Visibility == Visibility.Visible)
        {
            _overlay.Focus(FocusState.Programmatic);
        }
    }

    private void OnFocusManagerGotFocus(object? sender, FocusManagerGotFocusEventArgs args)
    {
        _ = sender;
        if (
            _closed
            || _removed
            || args.NewFocusedElement is not DependencyObject focused
            || IsWithinOverlay(focused)
        )
        {
            return;
        }

        FocusOverlay();
    }

    private bool IsWithinOverlay(DependencyObject node)
    {
        for (
            DependencyObject? current = node;
            current is not null;
            current = VisualTreeHelper.GetParent(current)
        )
        {
            if (ReferenceEquals(current, _overlay))
            {
                return true;
            }
        }

        return false;
    }

    private void Root_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        _ = sender;
        if (e.Key == VirtualKey.Escape)
        {
            e.Handled = true;
            RequestSkip();
            return;
        }

        if (
            e.Key
            is VirtualKey.Tab
                or VirtualKey.Up
                or VirtualKey.Down
                or VirtualKey.Left
                or VirtualKey.Right
                or VirtualKey.Home
                or VirtualKey.End
                or VirtualKey.PageUp
                or VirtualKey.PageDown
                or VirtualKey.Space
                or VirtualKey.Enter
        )
        {
            e.Handled = true;
        }
    }

    private void OnOverlayTapped(object sender, TappedRoutedEventArgs e)
    {
        _ = sender;
        e.Handled = true;
        RequestSkip();
    }

    private enum SplashPhase
    {
        Displaying,
        Exiting,
    }
}
