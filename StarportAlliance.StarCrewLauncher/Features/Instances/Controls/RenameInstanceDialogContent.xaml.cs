using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace StarportAlliance.StarCrewLauncher.Features.Instances.Controls;

internal sealed partial class RenameInstanceDialogContent : UserControl
{
    private readonly Func<string, InstanceNameValidationResult> _validate;
    private bool _isErrorExitAnimating;
    private bool _hasError;
    private string? _lastErrorText;

    public RenameInstanceDialogContent(
        string initialName,
        Func<string, InstanceNameValidationResult> validate
    )
    {
        ArgumentNullException.ThrowIfNull(validate);
        _validate = validate;
        InitializeComponent();
        InstanceErrorBar.RegisterPropertyChangedCallback(
            InfoBar.IsOpenProperty,
            OnInstanceErrorBarIsOpenChanged
        );
        NameInput.Text = initialName;
        ApplyValidation(NameInput.Text);
    }

    public event EventHandler<bool>? SaveAvailabilityChanged;

    public string InputText => NameInput.Text;

    public bool CanSubmit { get; private set; }

    private void NameInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        _ = sender;
        _ = e;
        ApplyValidation(NameInput.Text);
    }

    private void ApplyValidation(string value)
    {
        InstanceNameValidationResult result = _validate(value);
        CanSubmit = result.CanSubmit;
        SaveAvailabilityChanged?.Invoke(this, CanSubmit);

        _hasError = result.ErrorMessage is not null;
        if (result.ErrorMessage is { } error)
        {
            _lastErrorText = error;
            InstanceErrorBar.Message = error;
        }
        InstanceErrorBar.IsOpen = _hasError;
    }

    private void OnInstanceErrorBarIsOpenChanged(DependencyObject sender, DependencyProperty dp)
    {
        if (sender.GetValue(dp) is true && !_isErrorExitAnimating)
        {
            PlayInstanceErrorEnter();
        }
    }

    private void InstanceErrorBar_Closing(InfoBar sender, InfoBarClosingEventArgs args)
    {
        _ = sender;
        if (_isErrorExitAnimating)
        {
            _isErrorExitAnimating = false;
            return;
        }

        args.Cancel = true;
        _isErrorExitAnimating = true;
        if (string.IsNullOrEmpty(InstanceErrorBar.Message))
        {
            InstanceErrorBar.Message = _lastErrorText;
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
        if (_hasError)
        {
            _isErrorExitAnimating = false;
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
}
