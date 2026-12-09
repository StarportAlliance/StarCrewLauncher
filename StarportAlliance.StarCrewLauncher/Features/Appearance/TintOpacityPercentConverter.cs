using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;

namespace StarportAlliance.StarCrewLauncher.Features.Appearance;

internal sealed class TintOpacityPercentConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        _ = targetType;
        _ = parameter;
        _ = language;
        return value is double opacity
            ? string.Format(
                System.Globalization.CultureInfo.InvariantCulture,
                "{0}%",
                Math.Round(opacity * 100, MidpointRounding.AwayFromZero)
            )
            : DependencyProperty.UnsetValue;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        _ = value;
        _ = targetType;
        _ = parameter;
        _ = language;
        return DependencyProperty.UnsetValue;
    }
}
