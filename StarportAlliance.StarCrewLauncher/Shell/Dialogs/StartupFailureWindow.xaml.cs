using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.ApplicationModel.DataTransfer;
using Windows.Graphics;
using Windows.System;
using WinRT.Interop;

namespace StarportAlliance.StarCrewLauncher.Shell.Dialogs;

internal sealed partial class StartupFailureWindow : Window
{
    private const int WindowWidthDip = 520;
    private const int WindowHeightDip = 460;
    private const int DwmwaUseImmersiveDarkMode = 20;

    private readonly string _details;

    internal StartupFailureWindow(Exception exception, ElementTheme theme)
    {
        ArgumentNullException.ThrowIfNull(exception);
        InitializeComponent();
        _details = exception.ToString();
        Title = "StarCrew Launcher";
        Root.RequestedTheme = theme;
        SummaryText.Text = $"{exception.GetType().Name}：{exception.Message}";
        SystemText.Text = $"操作系统：{Environment.OSVersion.VersionString}";
        DetailsBox.Text = _details;
        string iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "Logo", "icon.ico");
        if (File.Exists(iconPath))
        {
            AppWindow.SetIcon(iconPath);
        }

        nint handle = WindowNative.GetWindowHandle(this);
        PlaceWindow(handle);
        Activated += OnFirstActivated;
    }

    private static void ApplyTitleBarTheme(nint handle, ElementTheme theme)
    {
        int dark = theme == ElementTheme.Dark ? 1 : 0;
        _ = DwmSetWindowAttribute(handle, DwmwaUseImmersiveDarkMode, ref dark, sizeof(int));
    }

    private void PlaceWindow(nint handle)
    {
        double scale = GetDpiForWindow(handle) / 96.0;
        RectInt32 work = DisplayArea
            .GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary)
            .WorkArea;
        int width = (int)(WindowWidthDip * scale);
        int height = (int)(WindowHeightDip * scale);
        AppWindow.MoveAndResize(
            new RectInt32(
                work.X + ((work.Width - width) / 2),
                work.Y + ((work.Height - height) / 2),
                width,
                height
            )
        );
    }

    private void OnFirstActivated(object sender, WindowActivatedEventArgs args)
    {
        _ = sender;
        _ = args;
        Activated -= OnFirstActivated;
        ApplyTitleBarTheme(WindowNative.GetWindowHandle(this), Root.ActualTheme);
        CloseButton.Focus(FocusState.Programmatic);
    }

    private void OnRootKeyDown(object sender, KeyRoutedEventArgs args)
    {
        _ = sender;
        if (args.Key != VirtualKey.Escape)
        {
            return;
        }

        args.Handled = true;
        Close();
    }

    private void OnCopyClicked(object sender, RoutedEventArgs args)
    {
        _ = sender;
        _ = args;
        try
        {
            DataPackage data = new();
            data.SetText(_details);
            Clipboard.SetContent(data);
            Clipboard.Flush();
        }
        catch (Exception)
        {
            return;
        }

        CopiedInfoBar.IsOpen = true;
    }

    private void OnCloseClicked(object sender, RoutedEventArgs args)
    {
        _ = sender;
        _ = args;
        Close();
    }

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial uint GetDpiForWindow(nint hWnd);

    [LibraryImport("dwmapi.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int DwmSetWindowAttribute(
        nint hwnd,
        int attribute,
        ref int value,
        int size
    );
}
