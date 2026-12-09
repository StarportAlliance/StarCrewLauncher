using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;
using StarportAlliance.StarCrewLauncher;
using StarportAlliance.StarCrewLauncher.Shared.Models;
using StarportAlliance.StarCrewLauncher.Shell;

namespace StarportAlliance.StarCrewLauncher.Features.Instances;

internal sealed partial class InstancesPage : Page
{
    private readonly FrameNavigationService _navigation =
        App.Services.GetRequiredService<FrameNavigationService>();

    public InstancesPage()
    {
        InitializeComponent();
    }

    internal InstancesViewModel? ViewModel { get; private set; }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = e.Parameter as InstancesViewModel;
        Bindings.Update();
    }

    private void InstanceCard_Click(object sender, RoutedEventArgs e)
    {
        _ = e;
        if (ViewModel is null || sender is not FrameworkElement { Tag: InstanceItemViewModel item })
        {
            return;
        }

        ViewModel.SelectInstance(item.Instance);
        _navigation.NavigateTo(
            NavigationTarget.InstanceDetails,
            ViewModel,
            new SlideNavigationTransitionInfo { Effect = SlideNavigationTransitionEffect.FromRight }
        );
    }
}
