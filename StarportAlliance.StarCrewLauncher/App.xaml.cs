using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;
using Microsoft.Windows.Storage;
using Serilog;
using StarportAlliance.StarCrewLauncher.Composition;
using StarportAlliance.StarCrewLauncher.Features.Instances;
using StarportAlliance.StarCrewLauncher.Platform;
using StarportAlliance.StarCrewLauncher.Shared.Services;
using StarportAlliance.StarCrewLauncher.Shared.Settings;
using StarportAlliance.StarCrewLauncher.Shell;
using StarportAlliance.StarCrewLauncher.Shell.Dialogs;

namespace StarportAlliance.StarCrewLauncher;

public sealed partial class App : Application
{
    private const string MainInstanceKey = "StarCrewLauncher.Main";

    private MainWindow? _window;

    internal static IServiceProvider Services { get; private set; } = null!;

    public App()
    {
        try
        {
            IDictionary<string, object> store = CreateSettingsStore();
            LoggingSettings loggingSettings = new LoggingSettings(store);
            LoggingBootstrap.Configure(loggingSettings);
            AttachGlobalExceptionHandlers();

            InitializeComponent();
            Services = BuildServices(store, loggingSettings);
            Services.GetRequiredService<StarDepotDownloaderLocator>().Find();
            WriteStartupSummary();
        }
        catch (Exception ex)
        {
            StartupFailureDialog.Show(ex);
            Environment.Exit(1);
        }
    }

    protected override async void OnLaunched(LaunchActivatedEventArgs args)
    {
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

        Services.GetRequiredService<InstanceCatalog>().CleanStaging();

        _window = Services.GetRequiredService<MainWindow>();
        _window.Activate();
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
