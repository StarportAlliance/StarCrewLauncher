using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Navigation;
using StarportAlliance.StarCrewLauncher;
using StarportAlliance.StarCrewLauncher.Features.Instances.Controls;
using StarportAlliance.StarCrewLauncher.Shared.Abstractions;
using StarportAlliance.StarCrewLauncher.Shared.Models;
using StarportAlliance.StarCrewLauncher.Shared.Services;
using StarportAlliance.StarCrewLauncher.Shell;
using StarportAlliance.StarCrewLauncher.Shell.Dialogs;

namespace StarportAlliance.StarCrewLauncher.Features.Instances;

internal sealed partial class InstanceDetailPage : Page
{
    private readonly AppStrings _strings = App.Services.GetRequiredService<AppStrings>();
    private readonly FrameNavigationService _navigation =
        App.Services.GetRequiredService<FrameNavigationService>();
    private readonly INotificationService _notifications =
        App.Services.GetRequiredService<INotificationService>();
    private readonly ILogger<InstanceDetailPage> _logger = App.Services.GetRequiredService<
        ILogger<InstanceDetailPage>
    >();

    public InstanceDetailPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    internal InstancesViewModel? ViewModel { get; private set; }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = e.Parameter as InstancesViewModel;
        UpdateBreadcrumb();
        Bindings.Update();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        if (SectionFrame.Content is not InstanceOverviewPage)
        {
            SectionFrame.Navigate(
                typeof(InstanceOverviewPage),
                ViewModel,
                new SuppressNavigationTransitionInfo()
            );
        }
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

    private async void SectionNav_ItemInvoked(
        NavigationView sender,
        NavigationViewItemInvokedEventArgs args
    )
    {
        _ = sender;
        if (args.InvokedItemContainer is not NavigationViewItem { Tag: string tag })
        {
            return;
        }

        try
        {
            switch (tag)
            {
                case "OpenFolder":
                    ViewModel?.OpenFolderCommand.Execute(null);
                    break;
                case "Rename":
                    await RenameAsync();
                    break;
                case "Delete":
                    await DeleteAsync();
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "实例详情页侧栏操作失败（{Tag}）", tag);
            _notifications.Notify(
                _strings.GetString("Instances_DetailActionFailed"),
                null,
                NotificationSeverity.Error
            );
        }
    }

    private async Task RenameAsync()
    {
        if (ContentDialogFactory.IsOpen || ViewModel?.SelectedInstance is not { } instance)
        {
            return;
        }

        RenameInstanceDialogContent content = new(instance.Name, ViewModel.ValidateRename);
        ContentDialog dialog = ContentDialogFactory.Create(
            XamlRoot,
            d =>
            {
                d.Title = _strings.GetString("Instances_RenameTitle");
                d.Content = content;
                d.PrimaryButtonText = _strings.GetString("Common_Save");
                d.CloseButtonText = _strings.GetString("Common_Cancel");
                d.DefaultButton = ContentDialogButton.Primary;
                d.IsPrimaryButtonEnabled = content.CanSubmit;
                content.SaveAvailabilityChanged += (_, canSubmit) =>
                    d.IsPrimaryButtonEnabled = canSubmit;
            }
        );
        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        if (ViewModel.ConfirmRename(content.InputText))
        {
            UpdateBreadcrumb();
        }
    }

    private async Task DeleteAsync()
    {
        if (ContentDialogFactory.IsOpen || ViewModel?.SelectedInstance is not { } instance)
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
