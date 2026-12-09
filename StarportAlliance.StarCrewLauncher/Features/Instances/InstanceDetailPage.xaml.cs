using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using StarportAlliance.StarCrewLauncher;
using StarportAlliance.StarCrewLauncher.Shared.Services;
using StarportAlliance.StarCrewLauncher.Shell;
using StarportAlliance.StarCrewLauncher.Shell.Dialogs;

namespace StarportAlliance.StarCrewLauncher.Features.Instances;

internal sealed partial class InstanceDetailPage : Page
{
    private readonly AppStrings _strings = App.Services.GetRequiredService<AppStrings>();
    private readonly FrameNavigationService _navigation =
        App.Services.GetRequiredService<FrameNavigationService>();

    public InstanceDetailPage()
    {
        InitializeComponent();
    }

    internal InstancesViewModel? ViewModel { get; private set; }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = e.Parameter as InstancesViewModel;
        UpdateBreadcrumb();
        Bindings.Update();
    }

    private void UpdateBreadcrumb() =>
        TitleBreadcrumb.ItemsSource = new[]
        {
            _strings.GetString("Instances_Title"),
            ViewModel?.DetailTitle ?? string.Empty,
        };

    private void TitleBreadcrumb_ItemClicked(
        BreadcrumbBar sender,
        BreadcrumbBarItemClickedEventArgs args
    )
    {
        _ = sender;
        if (args.Index == 0)
        {
            _navigation.GoBack();
        }
    }

    private void OpenFolderCard_Click(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        ViewModel?.OpenFolderCommand.Execute(null);
    }

    private async void RenameCard_Click(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        if (ViewModel?.SelectedInstance is not { } instance)
        {
            return;
        }

        TextBox input = new() { Text = instance.Name };
        ContentDialog dialog = ContentDialogFactory.Create(
            XamlRoot,
            d =>
            {
                d.Title = _strings.GetString("Instances_RenameTitle");
                d.Content = input;
                d.PrimaryButtonText = _strings.GetString("Common_Save");
                d.CloseButtonText = _strings.GetString("Common_Cancel");
                d.DefaultButton = ContentDialogButton.Primary;
            }
        );
        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        ViewModel.ConfirmRename(input.Text);
        UpdateBreadcrumb();
    }

    private async void DeleteCard_Click(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        if (ViewModel?.SelectedInstance is not { } instance)
        {
            return;
        }

        ContentDialog dialog = ContentDialogFactory.Create(
            XamlRoot,
            d =>
            {
                d.Title = _strings.GetString("Instances_DeleteTitle");
                d.Content = new TextBlock
                {
                    Text = _strings.Format("Instances_DeleteConfirmFormat", instance.Name),
                    TextWrapping = TextWrapping.Wrap,
                    IsTabStop = true,
                };
                d.PrimaryButtonText = _strings.GetString("Common_Delete");
                d.CloseButtonText = _strings.GetString("Common_Cancel");
                ContentDialogFactory.ConfigureDestructive(d);
            }
        );
        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        if (await ViewModel.ConfirmDeleteAsync())
        {
            _navigation.GoBack();
        }
    }
}
