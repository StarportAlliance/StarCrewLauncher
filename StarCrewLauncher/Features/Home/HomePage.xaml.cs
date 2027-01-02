using System.Numerics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using StarCrewLauncher.Features.Instances.Models;
using StarCrewLauncher.Platform;
using StarCrewLauncher.Shared.Services;
using StarCrewLauncher.Shell.Dialogs;

namespace StarCrewLauncher.Features.Home;

internal sealed partial class HomePage : Page
{
    private static readonly string[] StepLabelKeys =
    [
        "Launch_StepCheckFiles",
        "Launch_StepPrepareSteam",
        "Launch_StepSteamOnline",
        "Launch_StepLaunchGame",
    ];

    private readonly AppStrings _strings = App.Services.GetRequiredService<AppStrings>();
    private readonly TaskbarProgressService _taskbarProgress =
        App.Services.GetRequiredService<TaskbarProgressService>();
    private readonly ILogger<HomePage> _logger = App.Services.GetRequiredService<
        ILogger<HomePage>
    >();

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

    private void LaunchButton_Click(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        if (ViewModel is not { } viewModel)
        {
            return;
        }

        if (!viewModel.HasInstances)
        {
            viewModel.OpenDownload();
            return;
        }

        _ = RunLaunchFlowSafeAsync(viewModel);
    }

    private async Task RunLaunchFlowSafeAsync(HomeViewModel viewModel)
    {
        try
        {
            if (XamlRoot is null || ContentDialogFactory.IsOpen || !IsLoaded)
            {
                return;
            }

            await RunLaunchFlowAsync(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "启动流程弹窗执行异常");
            _taskbarProgress.Clear();
            viewModel.NotifyUnexpectedLaunchFailure();
        }
    }

    private async Task RunLaunchFlowAsync(HomeViewModel viewModel)
    {
        GameInstance target = viewModel.PrepareLaunchTarget();
        TextBlock[] icons = new TextBlock[StepLabelKeys.Length];
        StackPanel stepList = new() { Spacing = 10 };

        for (int i = 0; i < StepLabelKeys.Length; i++)
        {
            TextBlock icon = new()
            {
                Width = 24,
                Text = "○",
                FontSize = 14,
            };
            ApplyForeground(icon, "TextFillColorSecondaryBrush");
            TextBlock label = new() { Text = _strings.GetString(StepLabelKeys[i]), FontSize = 14 };
            ApplyForeground(label, "TextFillColorPrimaryBrush");

            Grid row = new();
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
            );
            row.Children.Add(icon);
            row.Children.Add(label);
            Grid.SetColumn(label, 1);

            icons[i] = icon;
            stepList.Children.Add(row);
        }

        TextBlock statusText = new()
        {
            Text = _strings.GetString("Launch_StepChecking"),
            TextWrapping = TextWrapping.Wrap,
        };
        ApplyForeground(statusText, "TextFillColorSecondaryBrush");
        ProgressBar bar = new()
        {
            Minimum = 0,
            Maximum = 100,
            IsIndeterminate = true,
        };
        StackPanel content = new()
        {
            MinWidth = 360,
            Spacing = 14,
            Children = { stepList, statusText, bar },
        };

        string cancelText = _strings.GetString("Common_Cancel");
        ContentDialog dialog = ContentDialogFactory.Create(XamlRoot, d =>
        {
            d.Title = _strings.Format("Launch_DialogTitleFormat", target.Name);
            d.Content = content;
            d.CloseButtonText = cancelText;
            d.DefaultButton = ContentDialogButton.None;
        });

        using CancellationTokenSource cts = new();
        bool progressActive = true;
        bool closingByCode = false;
        bool canCancel = true;
        dialog.Closing += (_, args) =>
        {
            if (closingByCode)
            {
                return;
            }

            if (!canCancel)
            {
                args.Cancel = true;
                return;
            }

            progressActive = false;
            cts.Cancel();
        };

        IProgress<LaunchProgressInfo> reporter = new Progress<LaunchProgressInfo>(info =>
        {
            if (!progressActive)
            {
                return;
            }

            int activeIndex = (int)info.Stage;
            for (int i = 0; i < icons.Length; i++)
            {
                if (i < activeIndex)
                {
                    icons[i].Text = "✓";
                    ApplyForeground(icons[i], "SystemFillColorSuccessBrush");
                }
                else if (i == activeIndex)
                {
                    icons[i].Text = "●";
                    ApplyForeground(icons[i], "AccentTextFillColorPrimaryBrush");
                }
                else
                {
                    icons[i].Text = "○";
                    ApplyForeground(icons[i], "TextFillColorSecondaryBrush");
                }
            }

            statusText.Text = info.Message;
            canCancel = info.CanCancel;
            dialog.CloseButtonText = canCancel ? cancelText : string.Empty;
        });

        Task<ContentDialogResult> showing = dialog.ShowAsync().AsTask();
        LaunchOutcome outcome;
        try
        {
            _taskbarProgress.SetIndeterminate();
            outcome = await viewModel.RunLaunchAsync(target, reporter, cts.Token);
        }
        catch (OperationCanceledException)
        {
            outcome = new LaunchOutcome(false, string.Empty, IsCancelled: true);
        }
        finally
        {
            progressActive = false;
            closingByCode = true;
            dialog.Hide();
            _taskbarProgress.Clear();
        }

        await showing;
        viewModel.CompleteLaunch(target, outcome, () => QueueRetryLaunch(viewModel));
    }

    private void QueueRetryLaunch(HomeViewModel viewModel)
    {
        DispatcherQueue.TryEnqueue(() =>
        {
            if (IsLoaded && ReferenceEquals(ViewModel, viewModel))
            {
                _ = RunLaunchFlowSafeAsync(viewModel);
            }
        });
    }

    private static void ApplyForeground(TextBlock target, string resourceKey)
    {
        if (
            Application.Current.Resources.TryGetValue(resourceKey, out object? value)
            && value is Brush brush
        )
        {
            target.Foreground = brush;
        }
    }

    private void UpdateHomeMask()
    {
        bool enabled = ViewModel?.HomeComponentMask == true;
        TitleMask.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
        LaunchButton.Translation = enabled ? new Vector3(0, 0, 32) : Vector3.Zero;
    }
}
