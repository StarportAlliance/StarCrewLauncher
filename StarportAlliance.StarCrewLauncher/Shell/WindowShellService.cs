using System.Runtime.InteropServices;
using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Graphics;
using WinRT.Interop;

namespace StarportAlliance.StarCrewLauncher.Shell;

internal sealed partial class WindowShellService
{
    private const double MinWidthDip = 1280.0 / 1.5;
    private const double MinHeightDip = 720.0 / 1.5;
    private const uint WM_GETMINMAXINFO = 0x24;
    private const uint WM_THEMECHANGED = 0x031A;

    private readonly Window _window;
    private readonly Grid _appTitleBar;
    private readonly NavigationView _navigationView;
    private readonly HighContrastWatcher _highContrast;
    private readonly nint _hwnd;
    private readonly SubclassProc _subclassProc;

    internal WindowShellService(
        Window window,
        Grid appTitleBar,
        NavigationView navigationView,
        HighContrastWatcher highContrast
    )
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(appTitleBar);
        ArgumentNullException.ThrowIfNull(navigationView);
        ArgumentNullException.ThrowIfNull(highContrast);
        _window = window;
        _appTitleBar = appTitleBar;
        _navigationView = navigationView;
        _highContrast = highContrast;
        _hwnd = WindowNative.GetWindowHandle(window);
        _subclassProc = WndSubclassProc;
        SetWindowSubclass(_hwnd, _subclassProc, 0, 0);
    }

    internal nint Handle => _hwnd;

    internal void InitializeTitleBar()
    {
        _window.ExtendsContentIntoTitleBar = true;
        _window.SetTitleBar(_appTitleBar);
        _window.AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
        _window.AppWindow.TitleBar.ButtonBackgroundColor = Colors.Transparent;
        _window.AppWindow.TitleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
        UpdateTitleBarDragMargin();
    }

    internal void PlaceWindow()
    {
        double scale = GetDpiForWindow(_hwnd) / 96.0;
        RectInt32 work = DisplayArea
            .GetFromWindowId(_window.AppWindow.Id, DisplayAreaFallback.Primary)
            .WorkArea;
        double workW = work.Width / scale;
        double workH = work.Height / scale;

        double minW = MinWidthDip;
        double minH = MinHeightDip;

        double defaultW = workW - 240;
        double defaultH = defaultW * 9.0 / 16.0;
        if (defaultH > workH - 120)
        {
            defaultH = workH - 120;
            defaultW = defaultH * 16.0 / 9.0;
        }

        defaultW = Math.Clamp(defaultW, Math.Min(minW, workW), workW);
        defaultH = Math.Clamp(defaultH, Math.Min(minH, workH), workH);

        int widthPhys = (int)(defaultW * scale);
        int heightPhys = (int)(defaultH * scale);

        _window.AppWindow.Resize(new SizeInt32(widthPhys, heightPhys));
        _window.AppWindow.Move(
            new PointInt32(
                work.X + (work.Width - widthPhys) / 2,
                work.Y + (work.Height - heightPhys) / 2
            )
        );
    }

    internal void BringToForeground()
    {
        if (
            _window.AppWindow.Presenter is OverlappedPresenter
            {
                State: OverlappedPresenterState.Minimized
            } presenter
        )
        {
            presenter.Restore();
        }

        _window.Activate();
        SetForegroundWindow(_hwnd);
    }

    private void UpdateTitleBarDragMargin() =>
        _appTitleBar.Margin = new Thickness(_navigationView.CompactPaneLength, 0, 0, 0);

    private nint WndSubclassProc(
        nint hWnd,
        uint uMsg,
        nint wParam,
        nint lParam,
        nuint uIdSubclass,
        nuint dwRefData
    )
    {
        if (uMsg == WM_GETMINMAXINFO)
        {
            MinMaxInfo mmi = Marshal.PtrToStructure<MinMaxInfo>(lParam);
            double scale = GetDpiForWindow(hWnd) / 96.0;
            mmi.MinTrackSize = new NativePoint
            {
                X = (int)Math.Round(MinWidthDip * scale),
                Y = (int)Math.Round(MinHeightDip * scale),
            };
            Marshal.StructureToPtr(mmi, lParam, false);
            return nint.Zero;
        }

        if (uMsg == WM_THEMECHANGED)
        {
            _highContrast.NotifyThemeChanged();
        }

        return DefSubclassProc(hWnd, uMsg, wParam, lParam);
    }

    private delegate nint SubclassProc(
        nint hWnd,
        uint uMsg,
        nint wParam,
        nint lParam,
        nuint uIdSubclass,
        nuint dwRefData
    );

    [LibraryImport("comctl32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetWindowSubclass(
        nint hWnd,
        SubclassProc pfnSubclass,
        nuint uIdSubclass,
        nuint dwRefData
    );

    [LibraryImport("comctl32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial nint DefSubclassProc(nint hWnd, uint uMsg, nint wParam, nint lParam);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial uint GetDpiForWindow(nint hWnd);

    [LibraryImport("user32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetForegroundWindow(nint hWnd);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo
    {
        public NativePoint Reserved;
        public NativePoint MaxSize;
        public NativePoint MaxPosition;
        public NativePoint MinTrackSize;
        public NativePoint MaxTrackSize;
    }
}
