using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace StarCrewLauncher.Shell.Dialogs;

internal static class ContentDialogFactory
{
    private static int _openCount;

    public static bool IsOpen => _openCount > 0;

    public static ContentDialog Create(XamlRoot xamlRoot, Action<ContentDialog>? configure = null)
    {
        ContentDialog dialog = new()
        {
            XamlRoot = xamlRoot,
            Style = (Style)Application.Current.Resources["LauncherContentDialogStyle"],
        };
        if (xamlRoot.Content is FrameworkElement root)
        {
            dialog.RequestedTheme = root.RequestedTheme;
        }
        dialog.Opened += (_, _) => _openCount++;
        dialog.Closed += (_, _) => _openCount--;
        configure?.Invoke(dialog);
        return dialog;
    }

    public static void ConfigureDestructive(ContentDialog dialog)
    {
        ResourceDictionary appResources = Application.Current.Resources;
        dialog.PrimaryButtonStyle = (Style)appResources["AccentButtonStyle"];
        dialog.Resources["AccentButtonBackground"] = appResources["CriticalButtonBackgroundBrush"];
        dialog.Resources["AccentButtonBackgroundPointerOver"] = appResources[
            "CriticalButtonBackgroundPointerOverBrush"
        ];
        dialog.Resources["AccentButtonBackgroundPressed"] = appResources[
            "CriticalButtonBackgroundPressedBrush"
        ];
        object whiteForeground = appResources["CriticalButtonForegroundBrush"];
        dialog.Resources["AccentButtonForeground"] = whiteForeground;
        dialog.Resources["AccentButtonForegroundPointerOver"] = whiteForeground;
        dialog.Resources["AccentButtonForegroundPressed"] = whiteForeground;
        dialog.PreviewKeyDown += (_, args) =>
        {
            if (
                (args.Key is VirtualKey.Enter or VirtualKey.Space)
                && FocusManager.GetFocusedElement(dialog.XamlRoot)
                    is Button { FocusState: FocusState.Programmatic }
            )
            {
                args.Handled = true;
            }
        };
    }
}
