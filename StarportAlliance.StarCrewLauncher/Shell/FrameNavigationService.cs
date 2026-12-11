using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;
using StarportAlliance.StarCrewLauncher.Features.About;
using StarportAlliance.StarCrewLauncher.Features.Appearance;
using StarportAlliance.StarCrewLauncher.Features.Download;
using StarportAlliance.StarCrewLauncher.Features.Home;
using StarportAlliance.StarCrewLauncher.Features.Instances;
using StarportAlliance.StarCrewLauncher.Features.Settings;
using StarportAlliance.StarCrewLauncher.Shared.Abstractions;
using StarportAlliance.StarCrewLauncher.Shared.Models;

namespace StarportAlliance.StarCrewLauncher.Shell;

internal sealed class FrameNavigationService : INavigationService
{
    internal event Action<NavigationTarget>? MainFrameNavigated;
    internal event Action<NavigationTarget>? SectionFrameNavigated;

    private readonly IServiceProvider _services;
    private readonly ILogger<FrameNavigationService> _logger;
    private Frame? _mainFrame;
    private Frame? _sectionFrame;
    private NavigationTarget? _mainTarget;
    private NavigationTarget? _sectionTarget;
    private NavigationTarget? _pendingSection;

    public FrameNavigationService(IServiceProvider services, ILogger<FrameNavigationService> logger)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(logger);
        _services = services;
        _logger = logger;
    }

    public void AttachMainFrame(Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        _mainFrame = frame;
        _mainFrame.Navigated += OnMainFrameNavigated;
    }

    public void AttachSectionFrame(Frame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        if (!ReferenceEquals(_sectionFrame, frame))
        {
            _sectionFrame?.Navigated -= OnSectionFrameNavigated;

            _sectionFrame = frame;
            _sectionFrame.Navigated += OnSectionFrameNavigated;
        }

        _sectionTarget = null;
    }

    public void DetachSectionFrame()
    {
        _sectionFrame?.Navigated -= OnSectionFrameNavigated;

        _sectionFrame = null;
        _sectionTarget = null;
    }

    public NavigationTarget? TakePendingSection()
    {
        NavigationTarget? pending = _pendingSection;
        _pendingSection = null;
        return pending;
    }

    public void NavigateTo(NavigationTarget target) => NavigateTo(target, null, null);

    public void NavigateTo(NavigationTarget target, NavigationTransitionInfo? transitionInfo) =>
        NavigateTo(target, null, transitionInfo);

    public void NavigateTo(
        NavigationTarget target,
        object? parameter,
        NavigationTransitionInfo? transitionInfo
    )
    {
        if (
            target
            is NavigationTarget.Appearance
                or NavigationTarget.Network
                or NavigationTarget.Others
                or NavigationTarget.About
        )
        {
            if (_sectionFrame is null)
            {
                _pendingSection = target;
                if (_mainTarget != NavigationTarget.Settings)
                {
                    NavigateTo(NavigationTarget.Settings, null, transitionInfo);
                }

                return;
            }

            if (_sectionTarget == target)
            {
                return;
            }

            NavigateSection(target, transitionInfo);
            return;
        }

        if (_mainTarget == target)
        {
            return;
        }

        NavigateMain(target, parameter, transitionInfo);
    }

    public void GoBack()
    {
        if (_sectionFrame?.CanGoBack == true)
        {
            _sectionFrame.GoBack();
            return;
        }

        if (_mainFrame?.CanGoBack == true)
        {
            _mainFrame.GoBack();
        }
    }

    public bool CanGoBack => _sectionFrame?.CanGoBack == true || _mainFrame?.CanGoBack == true;

    private void OnMainFrameNavigated(object sender, NavigationEventArgs e) =>
        ApplyNavigated(e, ref _mainTarget, MainFrameNavigated);

    private void OnSectionFrameNavigated(object sender, NavigationEventArgs e) =>
        ApplyNavigated(e, ref _sectionTarget, SectionFrameNavigated);

    private static void ApplyNavigated(
        NavigationEventArgs e,
        ref NavigationTarget? current,
        Action<NavigationTarget>? navigated
    )
    {
        NavigationTarget target = TargetOf(e.SourcePageType);
        current = target;
        navigated?.Invoke(target);
    }

    private void NavigateMain(
        NavigationTarget target,
        object? parameter,
        NavigationTransitionInfo? transitionInfo
    )
    {
        if (target != NavigationTarget.Settings)
        {
            _pendingSection = null;
        }

        Navigate(Require(_mainFrame, target), target, parameter, transitionInfo);
    }

    private void NavigateSection(
        NavigationTarget target,
        NavigationTransitionInfo? transitionInfo
    ) => Navigate(Require(_sectionFrame, target), target, null, transitionInfo);

    private void Navigate(
        Frame frame,
        NavigationTarget target,
        object? parameter,
        NavigationTransitionInfo? transitionInfo
    )
    {
        (Type pageType, Type? viewModelType) = Map(target);
        object? viewModel = viewModelType is null
            ? parameter
            : _services.GetRequiredService(viewModelType);
        _logger.LogDebug("导航到 {Target}", target);
        if (transitionInfo is null)
        {
            frame.Navigate(pageType, viewModel);
        }
        else
        {
            frame.Navigate(pageType, viewModel, transitionInfo);
        }
    }

    private static Frame Require(Frame? frame, NavigationTarget target) =>
        frame ?? throw new InvalidOperationException($"导航目标 {target} 的宿主帧尚未挂接。");

    private static (Type PageType, Type? ViewModelType) Map(NavigationTarget target) =>
        target switch
        {
            NavigationTarget.Home => (typeof(HomePage), typeof(HomeViewModel)),
            NavigationTarget.Settings => (typeof(SettingsPage), null),
            NavigationTarget.Instances => (typeof(InstancesPage), typeof(InstancesViewModel)),
            NavigationTarget.InstanceDetails => (typeof(InstanceDetailPage), null),
            NavigationTarget.Download => (typeof(DownloadPage), typeof(DownloadPageViewModel)),
            NavigationTarget.Install => (typeof(DownloadInstallPage), null),
            NavigationTarget.Appearance => (typeof(AppearancePage), typeof(AppearanceViewModel)),
            NavigationTarget.Network => (typeof(NetworkPage), typeof(NetworkViewModel)),
            NavigationTarget.Others => (typeof(OthersPage), typeof(OthersViewModel)),
            NavigationTarget.About => (typeof(AboutPage), typeof(AboutViewModel)),
            _ => throw new ArgumentOutOfRangeException(nameof(target), target, "未知的导航目标。"),
        };

    private static NavigationTarget TargetOf(Type pageType) =>
        pageType switch
        {
            _ when pageType == typeof(HomePage) => NavigationTarget.Home,
            _ when pageType == typeof(SettingsPage) => NavigationTarget.Settings,
            _ when pageType == typeof(InstancesPage) => NavigationTarget.Instances,
            _ when pageType == typeof(InstanceDetailPage) => NavigationTarget.InstanceDetails,
            _ when pageType == typeof(DownloadPage) => NavigationTarget.Download,
            _ when pageType == typeof(DownloadInstallPage) => NavigationTarget.Install,
            _ when pageType == typeof(AppearancePage) => NavigationTarget.Appearance,
            _ when pageType == typeof(NetworkPage) => NavigationTarget.Network,
            _ when pageType == typeof(OthersPage) => NavigationTarget.Others,
            _ when pageType == typeof(AboutPage) => NavigationTarget.About,
            _ => throw new ArgumentOutOfRangeException(
                nameof(pageType),
                pageType,
                "未知的页面类型。"
            ),
        };
}
