using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using StarportAlliance.StarCrewLauncher;
using StarportAlliance.StarCrewLauncher.Features.Download.Controls;
using StarportAlliance.StarCrewLauncher.Features.Download.Models;
using StarportAlliance.StarCrewLauncher.Platform;
using StarportAlliance.StarCrewLauncher.Shared.Services;
using StarportAlliance.StarCrewLauncher.Shell;
using StarportAlliance.StarCrewLauncher.Shell.Dialogs;

namespace StarportAlliance.StarCrewLauncher.Features.Download;

internal sealed partial class DownloadInstallPage : Page
{
    private readonly AppStrings _strings = App.Services.GetRequiredService<AppStrings>();
    private readonly ByteFormatter _byteFormatter =
        App.Services.GetRequiredService<ByteFormatter>();
    private readonly FrameNavigationService _navigation =
        App.Services.GetRequiredService<FrameNavigationService>();
    private readonly TaskbarProgressService _taskbarProgress =
        App.Services.GetRequiredService<TaskbarProgressService>();

    public DownloadInstallPage()
    {
        InitializeComponent();
        InstanceErrorBar.RegisterPropertyChangedCallback(
            InfoBar.IsOpenProperty,
            OnInstanceErrorBarIsOpenChanged
        );
    }

    internal DownloadPageViewModel? ViewModel { get; private set; }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = e.Parameter as DownloadPageViewModel;
        if (ViewModel is { } viewModel)
        {
            _instanceErrorText = viewModel.InstanceNameError;
            viewModel.PropertyChanged += OnViewModelPropertyChanged;
        }

        TitleBreadcrumb.ItemsSource = new[]
        {
            _strings.GetString("Download_Title"),
            ViewModel?.SelectedVersion?.VersionLabel ?? string.Empty,
        };
        Bindings.Update();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (ViewModel is { } viewModel)
        {
            viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }
    }

    private bool _isInstanceErrorExitAnimating;
    private string? _instanceErrorText;

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        _ = sender;
        if (
            e.PropertyName == nameof(DownloadPageViewModel.InstanceNameError)
            && ViewModel?.InstanceNameError is { } error
        )
        {
            _instanceErrorText = error;
        }
    }

    private void OnInstanceErrorBarIsOpenChanged(DependencyObject sender, DependencyProperty dp)
    {
        if (sender.GetValue(dp) is true && !_isInstanceErrorExitAnimating)
        {
            PlayInstanceErrorEnter();
        }
    }

    private void InstanceErrorBar_Closing(InfoBar sender, InfoBarClosingEventArgs args)
    {
        _ = sender;
        if (_isInstanceErrorExitAnimating)
        {
            _isInstanceErrorExitAnimating = false;
            return;
        }

        args.Cancel = true;
        _isInstanceErrorExitAnimating = true;
        if (string.IsNullOrEmpty(InstanceErrorBar.Message))
        {
            InstanceErrorBar.Message = _instanceErrorText;
        }

        InstanceErrorEnterStoryboard.Stop();
        double height = InstanceErrorHost.ActualHeight;
        InstanceErrorHost.Height = 0;
        InstanceErrorExitHeightAnimation.From = height;
        InstanceErrorExitStoryboard.Begin();
    }

    private void InstanceErrorExitStoryboard_Completed(object sender, object e)
    {
        _ = sender;
        _ = e;
        if (ViewModel?.HasInstanceNameError == true)
        {
            _isInstanceErrorExitAnimating = false;
            PlayInstanceErrorEnter();
            return;
        }

        InstanceErrorBar.IsOpen = false;
    }

    private void PlayInstanceErrorEnter()
    {
        InstanceErrorEnterStoryboard.Stop();
        InstanceErrorHost.Height = double.NaN;
        double width = InstanceErrorHost.ActualWidth;
        if (width <= 0)
        {
            return;
        }

        InstanceErrorHost.Measure(new Windows.Foundation.Size(width, double.PositiveInfinity));
        double target = InstanceErrorHost.DesiredSize.Height;
        if (target <= 0)
        {
            return;
        }

        InstanceErrorEnterHeightAnimation.To = target;
        InstanceErrorEnterStoryboard.Begin();
    }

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

    private void InstallButton_Click(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        _ = RunInstallAsync();
    }

    private async Task RunInstallAsync()
    {
        if (
            ViewModel is not { IsBusy: false } viewModel
            || viewModel.SelectedVersion is not GameVersionEntry entry
        )
        {
            return;
        }

        ProgressBar bar = new()
        {
            Minimum = 0,
            Maximum = 100,
            IsIndeterminate = true,
        };
        TextBlock status = new() { Text = _strings.GetString("Install_CheckingAccount") };
        TextBlock eta = new() { HorizontalAlignment = HorizontalAlignment.Right };
        Grid statusRow = new();
        statusRow.ColumnDefinitions.Add(
            new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
        );
        statusRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        statusRow.Children.Add(status);
        statusRow.Children.Add(eta);
        Grid.SetColumn(eta, 1);
        DownloadProgressFooter footer = new(_strings, _byteFormatter);
        footer.Root.Opacity = 0;
        ContentDialog progressDialog = ContentDialogFactory.Create(
            XamlRoot,
            d =>
            {
                d.Title = _strings.Format("Install_DialogTitleFormat", entry.VersionLabel);
                d.Content = new StackPanel
                {
                    Spacing = 8,
                    Children = { statusRow, bar, footer.Root },
                };
                d.CloseButtonText = _strings.GetString("Common_Cancel");
            }
        );

        using CancellationTokenSource cts = new();
        bool progressActive = true;
        progressDialog.Closing += (_, _) =>
        {
            progressActive = false;
            cts.Cancel();
            _taskbarProgress.Clear();
        };
        IProgress<DownloadProgressInfo> reporter = new Progress<DownloadProgressInfo>(info =>
        {
            if (!progressActive)
            {
                return;
            }

            bar.IsIndeterminate = info.Stage == DownloadStage.Preparing;
            bar.Value = info.Percent;
            status.Text = info.Message;
            switch (info.Stage)
            {
                case DownloadStage.Preparing:
                    _taskbarProgress.SetIndeterminate();
                    break;
                case DownloadStage.DownloadingGame:
                    _taskbarProgress.SetDeterminate(info.Percent);
                    break;
                default:
                    _taskbarProgress.Clear();
                    break;
            }

            if (info.Stage == DownloadStage.DownloadingGame)
            {
                footer.Root.Opacity = 1;
                footer.Apply(info);
                eta.Text = footer.Eta ?? string.Empty;
            }
        });

        Task<ContentDialogResult> showing = progressDialog.ShowAsync().AsTask();
        GameInstallResult? result = null;
        bool needsLogin = false;
        try
        {
            _taskbarProgress.SetIndeterminate();
            needsLogin = await viewModel.ValidateSessionAsync(cts.Token);
            if (!needsLogin && !cts.IsCancellationRequested)
            {
                result = await viewModel.InstallAsync(
                    entry,
                    viewModel.InstanceName,
                    reporter,
                    cts.Token
                );
            }
        }
        finally
        {
            progressActive = false;
            progressDialog.Hide();
            _taskbarProgress.Clear();
        }

        await showing;

        if (result is { IsSuccess: true })
        {
            _navigation.GoBack();
            return;
        }

        if (needsLogin && !cts.IsCancellationRequested)
        {
            await ShowLoginRequiredAsync();
        }
    }

    private async Task ShowLoginRequiredAsync()
    {
        ViewModel?.CancelSessionCheck();
        ContentDialog dialog = ContentDialogFactory.Create(
            XamlRoot,
            d =>
            {
                d.Title = _strings.GetString("DownloadBase_LoginHintTitle");
                d.Content = _strings.GetString("Download_LoginRequired");
                d.PrimaryButtonText = _strings.GetString("DownloadBase_GoLogin");
                d.CloseButtonText = _strings.GetString("DownloadBase_Later");
                d.DefaultButton = ContentDialogButton.Primary;
            }
        );

        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        DependencyObject? walker = this;
        while (walker is not null)
        {
            walker = VisualTreeHelper.GetParent(walker);
            if (walker is DownloadPage host)
            {
                host.ShowAccountSection();
                break;
            }
        }

        _navigation.GoBack();
    }
}
