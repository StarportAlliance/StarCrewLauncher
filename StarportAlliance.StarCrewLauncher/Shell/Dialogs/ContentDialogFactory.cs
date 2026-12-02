using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace StarportAlliance.StarCrewLauncher.Shell.Dialogs;

internal static class ContentDialogFactory
{
    private static int _openCount;

    public static bool IsOpen => _openCount > 0;

    public static ContentDialog Create(XamlRoot xamlRoot, Action<ContentDialog>? configure = null)
    {
        ContentDialog dialog = new()
        {
            XamlRoot = xamlRoot,
            Style = (Style)Application.Current.Resources["DefaultContentDialogStyle"],
        };
        dialog.Opened += (_, _) => _openCount++;
        dialog.Closed += (_, _) => _openCount--;
        configure?.Invoke(dialog);
        return dialog;
    }
}
