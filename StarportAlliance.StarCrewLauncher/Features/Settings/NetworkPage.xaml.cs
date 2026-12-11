using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace StarportAlliance.StarCrewLauncher.Features.Settings;

internal sealed partial class NetworkPage : Page
{
    public NetworkPage()
    {
        InitializeComponent();
    }

    internal NetworkViewModel? ViewModel { get; private set; }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = e.Parameter as NetworkViewModel;
        Bindings.Update();
    }

    private void TestButton_Click(object sender, RoutedEventArgs e) =>
        ViewModel?.TestConnectionCommand.Execute(null);

    private void ProxyPortBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is NumberBox box && double.IsNaN(box.Value) && ViewModel is not null)
        {
            box.Value = ViewModel.ProxyPort;
        }
    }

    private void TimeoutBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is NumberBox box && double.IsNaN(box.Value) && ViewModel is not null)
        {
            box.Value = ViewModel.NetworkTimeoutSeconds;
        }
    }
}
