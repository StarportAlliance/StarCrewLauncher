using System.ComponentModel;
using System.Numerics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace StarportAlliance.StarCrewLauncher.Features.Home;

public sealed partial class HomePage : Page
{
    public HomePage()
    {
        InitializeComponent();
    }

    internal HomeViewModel? ViewModel { get; private set; }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel = e.Parameter as HomeViewModel;
        Bindings.Update();
        if (ViewModel is not null)
        {
            ViewModel.PropertyChanged += OnViewModelPropertyChanged;
            UpdateInstanceCombo();
        }

        UpdateHomeMask();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        ViewModel?.PropertyChanged -= OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(HomeViewModel.HasInstances))
        {
            UpdateInstanceCombo();
        }
    }

    private void UpdateInstanceCombo() =>
        InstanceCombo.Visibility =
            ViewModel?.HasInstances == true ? Visibility.Visible : Visibility.Collapsed;

    private void UpdateHomeMask()
    {
        bool enabled = ViewModel?.HomeComponentMask == true;
        TitleMask.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
        Vector3 translation = enabled ? new Vector3(0, 0, 32) : Vector3.Zero;
        InstanceCombo.Translation = translation;
        LaunchButton.Translation = translation;
    }
}
