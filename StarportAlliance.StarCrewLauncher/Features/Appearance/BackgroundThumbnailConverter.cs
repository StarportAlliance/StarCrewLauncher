using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media.Imaging;

namespace StarportAlliance.StarCrewLauncher.Features.Appearance;

internal sealed class BackgroundThumbnailConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        _ = targetType;
        _ = parameter;
        _ = language;
        return value is string uri && uri.Length > 0 ? new BitmapImage(new Uri(uri)) : null!;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        _ = value;
        _ = targetType;
        _ = parameter;
        _ = language;
        return null!;
    }
}
