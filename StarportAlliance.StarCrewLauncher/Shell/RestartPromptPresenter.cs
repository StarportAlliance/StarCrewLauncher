using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;

namespace StarportAlliance.StarCrewLauncher.Shell;

internal sealed class RestartPromptPresenter
{
    private readonly InfoBar _restartBar;
    private readonly Button _restartButton;
    private readonly Storyboard _restartEnterStoryboard;
    private readonly Storyboard _restartExitStoryboard;
    private readonly AppRestarter _restarter;
    private long _isOpenCallbackToken;
    private bool _isRestartBarExitAnimating;

    internal RestartPromptPresenter(
        InfoBar restartBar,
        Button restartButton,
        Storyboard restartEnterStoryboard,
        Storyboard restartExitStoryboard,
        AppRestarter restarter
    )
    {
        ArgumentNullException.ThrowIfNull(restartBar);
        ArgumentNullException.ThrowIfNull(restartButton);
        ArgumentNullException.ThrowIfNull(restartEnterStoryboard);
        ArgumentNullException.ThrowIfNull(restartExitStoryboard);
        ArgumentNullException.ThrowIfNull(restarter);
        _restartBar = restartBar;
        _restartButton = restartButton;
        _restartEnterStoryboard = restartEnterStoryboard;
        _restartExitStoryboard = restartExitStoryboard;
        _restarter = restarter;
    }

    internal void Attach()
    {
        _restarter.RestartRequiredChanged += OnRestartRequiredChanged;
        _restartButton.Click += OnRestartClick;
        _isOpenCallbackToken = _restartBar.RegisterPropertyChangedCallback(
            InfoBar.IsOpenProperty,
            OnRestartBarIsOpenChanged
        );
        _restartBar.Closing += RestartBar_Closing;
        _restartExitStoryboard.Completed += RestartBarExitStoryboard_Completed;
        _restarter.RefreshRestartRequired();
        UpdateRestartBar();
    }

    internal void Detach()
    {
        _restarter.RestartRequiredChanged -= OnRestartRequiredChanged;
        _restartButton.Click -= OnRestartClick;
        _restartBar.Closing -= RestartBar_Closing;
        _restartExitStoryboard.Completed -= RestartBarExitStoryboard_Completed;
        if (_isOpenCallbackToken != 0)
        {
            _restartBar.UnregisterPropertyChangedCallback(
                InfoBar.IsOpenProperty,
                _isOpenCallbackToken
            );
        }
    }

    private void OnRestartRequiredChanged(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        UpdateRestartBar();
    }

    private void UpdateRestartBar() => _restartBar.IsOpen = _restarter.IsRestartRequired;

    private void OnRestartClick(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        _restarter.Restart();
    }

    private void OnRestartBarIsOpenChanged(DependencyObject sender, DependencyProperty property)
    {
        if (sender.GetValue(property) is true && !_isRestartBarExitAnimating)
        {
            _restartExitStoryboard.Stop();
            _restartEnterStoryboard.Begin();
        }
    }

    private void RestartBar_Closing(InfoBar sender, InfoBarClosingEventArgs args)
    {
        _ = sender;
        if (_isRestartBarExitAnimating)
        {
            _isRestartBarExitAnimating = false;
            return;
        }

        args.Cancel = true;
        _isRestartBarExitAnimating = true;
        _restartEnterStoryboard.Stop();
        _restartExitStoryboard.Begin();
    }

    private void RestartBarExitStoryboard_Completed(object? sender, object e)
    {
        _ = sender;
        _ = e;
        if (_restarter.IsRestartRequired)
        {
            _isRestartBarExitAnimating = false;
            _restartEnterStoryboard.Begin();
            return;
        }

        _restartBar.IsOpen = false;
    }
}
