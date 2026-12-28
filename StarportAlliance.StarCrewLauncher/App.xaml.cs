using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.Windows.AppLifecycle;
using Microsoft.Windows.Storage;
using Serilog;
using StarportAlliance.StarCrewLauncher.Composition;
using StarportAlliance.StarCrewLauncher.Features.Instances;
using StarportAlliance.StarCrewLauncher.Platform;
using StarportAlliance.StarCrewLauncher.Shared.Services;
using StarportAlliance.StarCrewLauncher.Shared.Settings;
using StarportAlliance.StarCrewLauncher.Shared.Theme;
using StarportAlliance.StarCrewLauncher.Shell;
using StarportAlliance.StarCrewLauncher.Shell.Dialogs;

namespace StarportAlliance.StarCrewLauncher;

public sealed partial class App : Application
{
    private const string MainInstanceKey = "StarCrewLauncher.Main";

    private MainWindow? _window;
    private Exception? _startupFailure;
    private IDictionary<string, object>? _settingsStore;
    private bool _startupFailureShown;
    private bool _xamlReady;

    internal static IServiceProvider Services { get; private set; } = null!;

    public App()
    {
        try
        {
            _settingsStore = CreateSettingsStore();
            LoggingSettings loggingSettings = new(_settingsStore);
            LoggingBootstrap.Configure(loggingSettings);
            AttachGlobalExceptionHandlers();

            InitializeComponent();
            _xamlReady = true;
            Services = BuildServices(_settingsStore, loggingSettings);
            Services.GetRequiredService<StarDepotDownloaderLocator>().Find();
            WriteStartupSummary();
        }
        catch (Exception ex)
        {
            _startupFailure = ex;
        }
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
        if (_startupFailure is not null)
        {
            ShowStartupFailureOnce(_startupFailure);
            return;
        }

        AppInstance mainInstance = AppInstance.FindOrRegisterForKey(MainInstanceKey);
        if (!mainInstance.IsCurrent)
        {
            await mainInstance.RedirectActivationToAsync(
                AppInstance.GetCurrent().GetActivatedEventArgs()
            );
            Exit();
            return;
        }

        DispatcherQueue dispatcher = DispatcherQueue.GetForCurrentThread();
        mainInstance.Activated += (_, _) =>
            dispatcher.TryEnqueue(() => _window?.BringToForeground());

        try
        {
            InstanceCatalog instances = Services.GetRequiredService<InstanceCatalog>();
            instances.Initialize();
            instances.CleanStaging();
            _window = Services.GetRequiredService<MainWindow>();
            _window.StartupFailed += OnMainWindowStartupFailed;
            _window.Activate();
        }
        catch (Exception exception)
        {
            ShowStartupFailureOnce(exception);
            return;
        }

        if (_startupFailureShown)
        {
            return;
        }

        _ = PrewarmAmongUsLogoAsync();
    }

    private async Task PrewarmAmongUsLogoAsync()
    {
        if (Resources["AmongUsLogoImage"] is not BitmapImage bitmap)
        {
            return;
        }

        Uri uri = new("ms-appx:///Assets/AmongUs.png");
        try
        {
            Windows.Storage.StorageFile file =
                await Windows.Storage.StorageFile.GetFileFromApplicationUriAsync(uri);
            using Windows.Storage.Streams.IRandomAccessStream stream = await file.OpenReadAsync();
            await bitmap.SetSourceAsync(stream);
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "预热 Among Us Logo 失败，回退到 URI 加载");
            bitmap.UriSource = uri;
        }
    }

    private void OnMainWindowStartupFailed(Exception exception) =>
        ShowStartupFailureOnce(exception);

    private void ShowStartupFailureOnce(Exception exception)
    {
        if (_startupFailureShown)
        {
            return;
        }

        _startupFailureShown = true;
        MainWindow? failedWindow = _window;
        _window = null;
        if (failedWindow is not null)
        {
            failedWindow.StartupFailed -= OnMainWindowStartupFailed;
            failedWindow.Close();
        }

        ShowStartupFailure(exception);
    }

    private void ShowStartupFailure(Exception exception)
    {
        try
        {
            if (!_xamlReady)
            {
                Current.Resources.MergedDictionaries.Add(new XamlControlsResources());
            }

            StartupFailureWindow window = new(exception, ResolveStartupFailureTheme());
            window.Activate();
            window.Closed += (_, _) => Environment.Exit(1);
            return;
        }
        catch (Exception) { }

        StartupFailureDialog.ShowFallback(exception);
        Environment.Exit(1);
    }

    private ElementTheme ResolveStartupFailureTheme()
    {
        if (_settingsStore is null)
        {
            return ElementTheme.Default;
        }

        return new ThemeSettings(_settingsStore).Theme switch
        {
            AppTheme.Light => ElementTheme.Light,
            AppTheme.Dark => ElementTheme.Dark,
            _ => ElementTheme.Default,
        };
    }

    private void AttachGlobalExceptionHandlers()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            Log.Fatal(e.ExceptionObject as Exception, "未处理的异常，进程即将终止");
            Log.CloseAndFlush();
        };

        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            Log.Error(e.Exception, "未观察到的任务异常");
            e.SetObserved();
        };

        UnhandledException += (_, e) =>
        {
            Log.Fatal(e.Exception, "UI 线程未处理的异常");
            Log.CloseAndFlush();
        };
    }

    private static void WriteStartupSummary() =>
        Log.Information(
            "StarCrew Launcher {Version} 启动：OS {Os}，架构 {Architecture}，语言 {Language}，日志目录 {LogDirectory}",
            AppInfo.Version,
            Environment.OSVersion.VersionString,
            RuntimeInformation.OSArchitecture,
            CultureInfo.CurrentUICulture.Name,
            AppPaths.LogDirectory
        );

    private static ServiceProvider BuildServices(
        IDictionary<string, object> store,
        LoggingSettings loggingSettings
    ) => new ServiceCollection().AddLauncherServices(store, loggingSettings).BuildServiceProvider();

    private static IDictionary<string, object> CreateSettingsStore() =>
        ApplicationData.GetDefault().LocalSettings.Values;
}
