using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using StarCrewLauncher.Features.Instances.Controls;
using StarCrewLauncher.Shared.Abstractions;
using StarCrewLauncher.Shared.Models;
using StarCrewLauncher.Shared.Services;
using StarCrewLauncher.Shell.Dialogs;

namespace StarCrewLauncher.Features.Instances;

internal sealed partial class InstanceOverviewPage : Page
{
    private readonly AppStrings _strings = App.Services.GetRequiredService<AppStrings>();
    private readonly INotificationService _notifications =
        App.Services.GetRequiredService<INotificationService>();
    private readonly ILogger<InstanceOverviewPage> _logger = App.Services.GetRequiredService<
        ILogger<InstanceOverviewPage>
    >();

    private InstanceItemViewModel? _observedItem;

    public InstanceOverviewPage()
    {
        InitializeComponent();
    }

    internal InstancesViewModel? ViewModel { get; private set; }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        Unsubscribe();
        ViewModel = e.Parameter as InstancesViewModel;
        Bindings.Update();
        if (ViewModel is not null)
        {
            ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        }
        SubscribeSelectedItem();
        RebuildCustomTagButtons();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        Unsubscribe();
        base.OnNavigatedFrom(e);
    }

    private void Unsubscribe()
    {
        if (ViewModel is not null)
        {
            ViewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }
        if (_observedItem is not null)
        {
            _observedItem.PropertyChanged -= OnSelectedItemPropertyChanged;
            _observedItem = null;
        }
    }

    private void SubscribeSelectedItem()
    {
        if (_observedItem is not null)
        {
            _observedItem.PropertyChanged -= OnSelectedItemPropertyChanged;
        }
        _observedItem = ViewModel?.SelectedItem;
        if (_observedItem is not null)
        {
            _observedItem.PropertyChanged += OnSelectedItemPropertyChanged;
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        _ = sender;
        if (e.PropertyName == nameof(InstancesViewModel.SelectedItem))
        {
            SubscribeSelectedItem();
            RebuildCustomTagButtons();
        }
    }

    private void OnSelectedItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        _ = sender;
        if (e.PropertyName == nameof(InstanceItemViewModel.CustomTags))
        {
            RebuildCustomTagButtons();
        }
    }

    private void RebuildCustomTagButtons()
    {
        CustomTagWrapPanel.Children.Clear();
        if (ViewModel?.SelectedItem is { } item)
        {
            foreach (string tag in item.CustomTags)
            {
                Button button = new()
                {
                    Style = (Style)Application.Current.Resources["CustomTagBadgeButtonStyle"],
                    Content = tag,
                    Tag = tag,
                };
                AutomationProperties.SetName(button, tag);
                ToolTipService.SetToolTip(
                    button,
                    _strings.GetString("Instances_CustomTagEditTitle")
                );
                button.Click += CustomTagButton_Click;
                CustomTagWrapPanel.Children.Add(button);
            }
        }

        CustomTagWrapPanel.Children.Add(AddCustomTagButton);
        bool canAdd = ViewModel?.SelectedItem?.CanAddCustomTag ?? false;
        AddCustomTagButton.IsEnabled = canAdd;
        ToolTipService.SetToolTip(
            AddCustomTagButton,
            _strings.GetString(canAdd ? "Instances_CustomTagAdd" : "Instances_CustomTagsLimitHint")
        );
    }

    private async void AddCustomTagButton_Click(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        try
        {
            await AddCustomTagAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "添加自定义标签弹窗失败");
            _notifications.Notify(
                _strings.GetString("Instances_DetailActionFailed"),
                null,
                NotificationSeverity.Error
            );
        }
    }

    private async void CustomTagButton_Click(object sender, RoutedEventArgs e)
    {
        _ = e;
        if (sender is not FrameworkElement { Tag: string tag })
        {
            return;
        }

        try
        {
            await EditCustomTagAsync(tag);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "编辑自定义标签弹窗失败");
            _notifications.Notify(
                _strings.GetString("Instances_DetailActionFailed"),
                null,
                NotificationSeverity.Error
            );
        }
    }

    private async Task AddCustomTagAsync()
    {
        if (ContentDialogFactory.IsOpen || ViewModel is not { SelectedInstance: not null })
        {
            return;
        }

        CustomTagDialogContent content = new(
            string.Empty,
            value => ViewModel.ValidateCustomTag(value),
            ViewModel.DescribeCustomTagIssue
        );
        ContentDialog dialog = ContentDialogFactory.Create(
            XamlRoot,
            d =>
            {
                d.Title = _strings.GetString("Instances_CustomTagAddTitle");
                d.Content = content;
                d.PrimaryButtonText = _strings.GetString("Common_Add");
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

        ViewModel.ConfirmAddCustomTag(content.InputText);
    }

    private async Task EditCustomTagAsync(string currentTag)
    {
        if (ContentDialogFactory.IsOpen || ViewModel is not { SelectedInstance: not null })
        {
            return;
        }

        CustomTagDialogContent content = new(
            currentTag,
            value => ViewModel.ValidateCustomTag(value, currentTag),
            ViewModel.DescribeCustomTagIssue
        );
        ContentDialog dialog = ContentDialogFactory.Create(
            XamlRoot,
            d =>
            {
                d.Title = _strings.GetString("Instances_CustomTagEditTitle");
                d.Content = content;
                d.PrimaryButtonText = _strings.GetString("Common_Save");
                d.SecondaryButtonText = _strings.GetString("Common_Delete");
                d.SecondaryButtonStyle = (Style)
                    Application.Current.Resources["CriticalButtonStyle"];
                d.CloseButtonText = _strings.GetString("Common_Cancel");
                d.DefaultButton = ContentDialogButton.Primary;
                d.IsPrimaryButtonEnabled = content.CanSubmit;
                content.SaveAvailabilityChanged += (_, canSubmit) =>
                    d.IsPrimaryButtonEnabled = canSubmit;
            }
        );

        ContentDialogResult result = await dialog.ShowAsync();
        if (result == ContentDialogResult.Primary)
        {
            ViewModel.ConfirmEditCustomTag(currentTag, content.InputText);
        }
        else if (result == ContentDialogResult.Secondary)
        {
            ViewModel.RemoveCustomTag(currentTag);
        }
    }
}
