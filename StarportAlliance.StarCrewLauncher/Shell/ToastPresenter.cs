using CommunityToolkit.WinUI.Behaviors;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using StarportAlliance.StarCrewLauncher.Shared.Abstractions;
using StarportAlliance.StarCrewLauncher.Shared.Models;

namespace StarportAlliance.StarCrewLauncher.Shell;

internal sealed class ToastPresenter
{
    private readonly InfoBar _toastBar;
    private readonly StackedNotificationsBehavior _toastQueue;
    private readonly Storyboard _toastEnterStoryboard;
    private readonly Storyboard _toastExitStoryboard;
    private readonly INotificationService _notifications;
    private long _isOpenCallbackToken;
    private bool _isToastExitAnimating;

    internal ToastPresenter(
        InfoBar toastBar,
        StackedNotificationsBehavior toastQueue,
        Storyboard toastEnterStoryboard,
        Storyboard toastExitStoryboard,
        INotificationService notifications
    )
    {
        ArgumentNullException.ThrowIfNull(toastBar);
        ArgumentNullException.ThrowIfNull(toastQueue);
        ArgumentNullException.ThrowIfNull(toastEnterStoryboard);
        ArgumentNullException.ThrowIfNull(toastExitStoryboard);
        ArgumentNullException.ThrowIfNull(notifications);
        _toastBar = toastBar;
        _toastQueue = toastQueue;
        _toastEnterStoryboard = toastEnterStoryboard;
        _toastExitStoryboard = toastExitStoryboard;
        _notifications = notifications;
    }

    internal void Attach()
    {
        _notifications.Requested += OnNotificationRequested;
        _isOpenCallbackToken = _toastBar.RegisterPropertyChangedCallback(
            InfoBar.IsOpenProperty,
            OnToastIsOpenChanged
        );
        _toastBar.Closing += ToastBar_Closing;
        _toastExitStoryboard.Completed += ToastExitStoryboard_Completed;
    }

    internal void Detach()
    {
        _notifications.Requested -= OnNotificationRequested;
        _toastBar.Closing -= ToastBar_Closing;
        _toastExitStoryboard.Completed -= ToastExitStoryboard_Completed;
        if (_isOpenCallbackToken != 0)
        {
            _toastBar.UnregisterPropertyChangedCallback(
                InfoBar.IsOpenProperty,
                _isOpenCallbackToken
            );
        }
    }

    private void OnNotificationRequested(object? sender, NotificationMessage message)
    {
        _ = sender;
        ShowToast(
            message.Title,
            message.Message,
            message.Severity switch
            {
                NotificationSeverity.Success => InfoBarSeverity.Success,
                NotificationSeverity.Warning => InfoBarSeverity.Warning,
                NotificationSeverity.Error => InfoBarSeverity.Error,
                _ => InfoBarSeverity.Informational,
            },
            message.Action
        );
    }

    private void ShowToast(
        string title,
        string? message,
        InfoBarSeverity severity,
        NotificationAction? action = null,
        int autoCloseSeconds = 4
    )
    {
        Notification notification = new()
        {
            Title = title,
            Message = message ?? string.Empty,
            Severity = severity,
            Duration = TimeSpan.FromSeconds(autoCloseSeconds),
        };

        if (action is not null)
        {
            Button button = new() { Content = action.Label };
            button.Click += (_, _) => action.Callback();
            notification.ActionButton = button;
        }

        _toastQueue.Show(notification);
    }

    private void OnToastIsOpenChanged(DependencyObject sender, DependencyProperty property)
    {
        _ = property;
        if (sender.GetValue(property) is true && !_isToastExitAnimating)
        {
            _toastExitStoryboard.Stop();
            _toastEnterStoryboard.Begin();
        }
    }

    private void ToastBar_Closing(InfoBar sender, InfoBarClosingEventArgs args)
    {
        _ = sender;
        if (_isToastExitAnimating)
        {
            _isToastExitAnimating = false;
            return;
        }

        args.Cancel = true;
        _isToastExitAnimating = true;
        _toastEnterStoryboard.Stop();
        _toastExitStoryboard.Begin();
    }

    private void ToastExitStoryboard_Completed(object? sender, object e)
    {
        _ = sender;
        _ = e;
        _toastBar.IsOpen = false;
    }
}
