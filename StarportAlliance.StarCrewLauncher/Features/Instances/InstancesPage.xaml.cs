using CommunityToolkit.WinUI.Controls;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using StarportAlliance.StarCrewLauncher;
using StarportAlliance.StarCrewLauncher.Features.Instances.Models;
using StarportAlliance.StarCrewLauncher.Shared.Services;
using StarportAlliance.StarCrewLauncher.Shell.Dialogs;

namespace StarportAlliance.StarCrewLauncher.Features.Instances;

public sealed partial class InstancesPage : Page
{
    private readonly AppStrings _strings = App.Services.GetRequiredService<AppStrings>();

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
        if (ViewModel is not null)
        {
            ViewModel.RenameRequested += OnRenameRequested;
            ViewModel.DeleteRequested += OnDeleteRequested;
            ViewModel.DetailsRequested += OnDetailsRequested;
        }
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (ViewModel is not null)
        {
            ViewModel.RenameRequested -= OnRenameRequested;
            ViewModel.DeleteRequested -= OnDeleteRequested;
            ViewModel.DetailsRequested -= OnDetailsRequested;
        }
    }

    private async void OnRenameRequested(object? sender, GameInstance instance)
    {
        if (ViewModel is null)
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

        ViewModel.ConfirmRename(instance, input.Text);
    }

    private async void OnDeleteRequested(object? sender, GameInstance instance)
    {
        if (ViewModel is null)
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
                };
                d.PrimaryButtonText = _strings.GetString("Common_Delete");
                d.CloseButtonText = _strings.GetString("Common_Cancel");
                d.DefaultButton = ContentDialogButton.Close;
            }
        );
        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        await ViewModel.ConfirmDeleteAsync(instance);
    }

    private void OnDetailsRequested(object? sender, GameInstance instance)
    {
        if (ViewModel is null)
        {
            return;
        }

        string version =
            instance.GameVersionLabel ?? _strings.GetString("Instances_UnknownVersion");
        string created =
            instance
                .CreatedAt?.ToLocalTime()
                .ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture)
            ?? _strings.GetString("Instances_Unknown");
        string lastLaunched =
            instance
                .LastLaunchedAt?.ToLocalTime()
                .ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture)
            ?? _strings.GetString("Instances_NeverLaunched");
        string stateText = InstanceStateText.Get(_strings, instance.State);

        ContentDialog dialog = ContentDialogFactory.Create(
            XamlRoot,
            d =>
            {
                d.Title = _strings.Format("Instances_DetailsTitleFormat", instance.Name);
                d.Content = new TextBlock
                {
                    Text = _strings.Format(
                        "Instances_DetailsFormat",
                        version,
                        stateText,
                        instance.InstallDirectory,
                        created,
                        lastLaunched
                    ),
                    TextWrapping = TextWrapping.Wrap,
                };
                d.CloseButtonText = _strings.GetString("Common_Ok");
            }
        );
        _ = dialog.ShowAsync();
    }
}
