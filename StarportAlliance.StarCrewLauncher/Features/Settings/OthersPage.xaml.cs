using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace StarportAlliance.StarCrewLauncher.Features.Settings;

internal sealed partial class OthersPage : Page
{
    public OthersPage()
    {
        InitializeComponent();
    }

    internal OthersViewModel? ViewModel { get; private set; }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = e.Parameter as OthersViewModel;
        Bindings.Update();
    }

    private void FolderCard_Click(object sender, RoutedEventArgs e) =>
        ViewModel?.OpenLogFolderCommand.Execute(null);

    private void RetentionBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is NumberBox box && double.IsNaN(box.Value) && ViewModel is not null)
        {
            box.Value = ViewModel.RetentionDays;
        }
    }

    private void VersionExpiryBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is NumberBox box && double.IsNaN(box.Value) && ViewModel is not null)
        {
            box.Value = ViewModel.VersionCacheHours;
        }
    }

    private void AuthCacheBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is NumberBox box && double.IsNaN(box.Value) && ViewModel is not null)
        {
            box.Value = ViewModel.AuthCacheSeconds;
        }
    }

    private void NetworkTimeoutBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is NumberBox box && double.IsNaN(box.Value) && ViewModel is not null)
        {
            box.Value = ViewModel.NetworkTimeoutSeconds;
        }
    }
}
