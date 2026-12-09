using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace StarportAlliance.StarCrewLauncher.Features.Home;

internal sealed partial class HomePage : Page
{
    public HomePage()
    {
        InitializeComponent();
    }

    internal HomeViewModel? ViewModel { get; private set; }

    public static Visibility GetTextVisibility(string? text) =>
        string.IsNullOrWhiteSpace(text) ? Visibility.Collapsed : Visibility.Visible;

    public static Thickness ToButtonPadding(double horizontal) => new(horizontal, 0, horizontal, 0);

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = e.Parameter as HomeViewModel;
        Bindings.Update();
        UpdateHomeMask();
    }

    private void OnInstanceItemClick(object sender, ItemClickEventArgs e)
    {
        _ = sender;
        _ = e;
        InstanceFlyout.Hide();
    }

    private void UpdateHomeMask()
    {
        bool enabled = ViewModel?.HomeComponentMask == true;
        TitleMask.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
        LaunchButton.Translation = enabled ? new Vector3(0, 0, 32) : Vector3.Zero;
    }
}
