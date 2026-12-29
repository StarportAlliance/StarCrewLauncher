using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace StarCrewLauncher.Features.Instances.Controls;

internal sealed partial class CustomTagDialogContent : UserControl
{
    private readonly Func<string, CustomTagCheckResult> _validate;
    private readonly Func<CustomTagIssue, string?> _describeIssue;
    private bool _isErrorExitAnimating;
    private bool _hasError;
    private string? _lastErrorText;

    public CustomTagDialogContent(
        string initialTag,
        Func<string, CustomTagCheckResult> validate,
        Func<CustomTagIssue, string?> describeIssue
    )
    {
        ArgumentNullException.ThrowIfNull(validate);
        ArgumentNullException.ThrowIfNull(describeIssue);
        _validate = validate;
        _describeIssue = describeIssue;
        InitializeComponent();
        TagErrorBar.RegisterPropertyChangedCallback(
            InfoBar.IsOpenProperty,
            OnTagErrorBarIsOpenChanged
        );
        TagInput.Text = initialTag;
        ApplyValidation(TagInput.Text);
    }

    public event EventHandler<bool>? SaveAvailabilityChanged;

    public string InputText => TagInput.Text;

    public bool CanSubmit { get; private set; }

    private void TagInput_TextChanged(object sender, TextChangedEventArgs e)
    {
        _ = sender;
        _ = e;
        ApplyValidation(TagInput.Text);
    }

    private void ApplyValidation(string value)
    {
        CustomTagCheckResult result = _validate(value);
        CanSubmit = result.CanSubmit;
        SaveAvailabilityChanged?.Invoke(this, CanSubmit);

        bool showError =
            result.Issue != CustomTagIssue.None && result.Issue != CustomTagIssue.Empty;
        if (showError && _describeIssue(result.Issue) is { } error)
        {
            _lastErrorText = error;
            TagErrorBar.Message = error;
        }
        TagErrorBar.IsOpen = showError;
        _hasError = showError;
    }

    private void OnTagErrorBarIsOpenChanged(DependencyObject sender, DependencyProperty dp)
    {
        if (sender.GetValue(dp) is true && !_isErrorExitAnimating)
        {
            PlayTagErrorEnter();
        }
    }

    private void TagErrorBar_Closing(InfoBar sender, InfoBarClosingEventArgs args)
    {
        _ = sender;
        if (_isErrorExitAnimating)
        {
            _isErrorExitAnimating = false;
            return;
        }

        args.Cancel = true;
        _isErrorExitAnimating = true;
        if (string.IsNullOrEmpty(TagErrorBar.Message))
        {
            TagErrorBar.Message = _lastErrorText;
        }

        TagErrorEnterStoryboard.Stop();
        double height = TagErrorHost.ActualHeight;
        TagErrorHost.Height = 0;
        TagErrorExitHeightAnimation.From = height;
        TagErrorExitStoryboard.Begin();
    }

    private void TagErrorExitStoryboard_Completed(object sender, object e)
    {
        _ = sender;
        _ = e;
        if (_hasError)
        {
            _isErrorExitAnimating = false;
            PlayTagErrorEnter();
            return;
        }

        TagErrorBar.IsOpen = false;
    }

    private void PlayTagErrorEnter()
    {
        TagErrorEnterStoryboard.Stop();
        TagErrorHost.Height = double.NaN;
        double width = TagErrorHost.ActualWidth;
        if (width <= 0)
        {
            return;
        }

        TagErrorHost.Measure(new Windows.Foundation.Size(width, double.PositiveInfinity));
        double target = TagErrorHost.DesiredSize.Height;
        if (target <= 0)
        {
            return;
        }

        TagErrorEnterHeightAnimation.To = target;
        TagErrorEnterStoryboard.Begin();
    }
}
