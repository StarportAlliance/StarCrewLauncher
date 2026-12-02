using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using StarportAlliance.StarCrewLauncher;
using StarportAlliance.StarCrewLauncher.Shared.Services;
using StarportAlliance.StarCrewLauncher.Shell.Dialogs;

namespace StarportAlliance.StarCrewLauncher.Features.About;

public sealed partial class AboutPage : Page
{
    private readonly AppStrings _strings = App.Services.GetRequiredService<AppStrings>();

    public AboutPage()
    {
        InitializeComponent();
    }

    internal AboutViewModel? ViewModel { get; private set; }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = e.Parameter as AboutViewModel;
        Bindings.Update();
        ViewModel?.UpdateAvailable += OnUpdateAvailable;
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (ViewModel is not null)
        {
            ViewModel.UpdateAvailable -= OnUpdateAvailable;
        }
    }

    private async void WebsiteCard_Click(object sender, RoutedEventArgs e) =>
        await OpenUriAsync("https://stcrew.app");

    private async void FeedbackCard_Click(object sender, RoutedEventArgs e) =>
        await OpenUriAsync("https://github.com/StarportAlliance/StarCrewLauncher/issues");

    private async void LicenseCard_Click(object sender, RoutedEventArgs e) =>
        await OpenUriAsync(
            "https://github.com/StarportAlliance/StarCrewLauncher/blob/main/LICENSE"
        );

    private async void WindowsAppSdkLicenseCard_Click(object sender, RoutedEventArgs e) =>
        await OpenUriAsync("https://github.com/microsoft/WindowsAppSDK/blob/main/LICENSE");

    private async void CommunityToolkitLicenseCard_Click(object sender, RoutedEventArgs e) =>
        await OpenUriAsync("https://github.com/CommunityToolkit/Windows/blob/main/License.md");

    private async void StarDepotDownloaderLicenseCard_Click(object sender, RoutedEventArgs e) =>
        await OpenUriAsync(
            "https://github.com/StarportAlliance/StarDepotDownloader/blob/master/LICENSE"
        );

    private async void FluentlauncherLicenseCard_Click(object sender, RoutedEventArgs e) =>
        await OpenUriAsync(
            "https://github.com/Xcube-Studio/Natsurainko.FluentLauncher/blob/main/LICENSE"
        );

    private static Task OpenUriAsync(string uri) => AboutViewModel.OpenUriAsync(uri);

    private async void OnUpdateAvailable(object? sender, string version)
    {
        if (ViewModel is null)
        {
            return;
        }

        ContentDialog confirm = ContentDialogFactory.Create(
            XamlRoot,
            d =>
            {
                d.Title = _strings.GetString("About_UpdateAvailableTitle");
                d.Content = _strings.Format("About_UpdateAvailableContentFormat", version);
                d.PrimaryButtonText = _strings.GetString("Common_Install");
                d.CloseButtonText = _strings.GetString("Common_Later");
                d.DefaultButton = ContentDialogButton.Primary;
            }
        );
        if (await confirm.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        await ViewModel.OpenInstallerAsync(version);
    }
}
