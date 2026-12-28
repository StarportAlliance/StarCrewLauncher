using CommunityToolkit.WinUI.Controls;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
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
        _ = sender;
        if (ViewModel is null || sender is not FrameworkElement { Tag: InstanceItemViewModel item })
        {
            return;
        }

        if (e.OriginalSource is DependencyObject source && IsFavoriteButtonSource(source))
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

    private void FavoriteButton_Click(object sender, RoutedEventArgs e)
    {
        _ = e;
        if (ViewModel is not null && sender is FrameworkElement { Tag: InstanceItemViewModel item })
        {
            ViewModel.ToggleFavorite(item);
        }
    }

    private void InstanceCard_PointerEntered(object sender, PointerRoutedEventArgs e)
    {
        _ = e;
        if (sender is FrameworkElement { Tag: InstanceItemViewModel item })
        {
            item.IsHovered = true;
        }
    }

    private void InstanceCard_PointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (
            sender is SettingsCard card
            && card.Tag is InstanceItemViewModel item
            && !IsInsideCard(card, e)
        )
        {
            item.IsHovered = false;
        }
    }

    private void FavoriteButton_GotFocus(object sender, RoutedEventArgs e)
    {
        _ = e;
        if (sender is FrameworkElement { Tag: InstanceItemViewModel item })
        {
            item.IsHovered = true;
        }
    }

    private void FavoriteButton_LostFocus(object sender, RoutedEventArgs e)
    {
        _ = e;
        if (sender is FrameworkElement { Tag: InstanceItemViewModel item })
        {
            item.IsHovered = false;
        }
    }

    private static bool IsInsideCard(SettingsCard card, PointerRoutedEventArgs e)
    {
        Windows.Foundation.Point position = e.GetCurrentPoint(card).Position;
        return position.X >= 0
            && position.X <= card.ActualWidth
            && position.Y >= 0
            && position.Y <= card.ActualHeight;
    }

    private static bool IsFavoriteButtonSource(DependencyObject source)
    {
        for (DependencyObject? current = source; current is not null; )
        {
            if (current is Button { Name: "FavoriteButton" })
            {
                return true;
            }

            if (current is SettingsCard)
            {
                return false;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return false;
    }
}
