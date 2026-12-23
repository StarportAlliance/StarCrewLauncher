using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using StarportAlliance.StarCrewLauncher.Features.About;
using StarportAlliance.StarCrewLauncher.Features.Appearance;
using StarportAlliance.StarCrewLauncher.Features.Download;
using StarportAlliance.StarCrewLauncher.Features.Home;
using StarportAlliance.StarCrewLauncher.Features.Instances;
using StarportAlliance.StarCrewLauncher.Features.Settings;
using StarportAlliance.StarCrewLauncher.Platform;
using StarportAlliance.StarCrewLauncher.Shared.Abstractions;
using StarportAlliance.StarCrewLauncher.Shared.Services;
using StarportAlliance.StarCrewLauncher.Shared.Settings;
using StarportAlliance.StarCrewLauncher.Shared.Theme;
using StarportAlliance.StarCrewLauncher.Shell;
using WinRT.Interop;

namespace StarportAlliance.StarCrewLauncher.Composition;

internal static class ServiceCollectionExtensions
{
    public static IServiceCollection AddLauncherServices(
        this IServiceCollection services,
        IDictionary<string, object> store,
        LoggingSettings loggingSettings
    )
    {
        services.AddLogging(builder => builder.AddSerilog(Log.Logger, dispose: false));
        services.AddSingleton(store);
        services.AddSingleton(loggingSettings);
        services.AddSharedServices(store);
        services.AddPlatformServices();
        services.AddShellServices();
        services.AddHomeFeature();
        services.AddInstancesFeature();
        services.AddDownloadFeature();
        services.AddAppearanceFeature();
        services.AddSettingsFeature();
        services.AddAboutFeature();
        services.AddSingleton(sp => new MainWindow(
            sp.GetRequiredService<ThemeSettings>(),
            sp.GetRequiredService<SystemFontCatalog>(),
            sp.GetRequiredService<INotificationService>(),
            sp.GetRequiredService<FrameNavigationService>(),
            sp.GetRequiredService<IFilePickerService>(),
            sp.GetRequiredService<HighContrastWatcher>(),
            sp.GetRequiredService<IBackdropSupport>(),
            sp.GetRequiredService<AppRestarter>(),
            sp.GetRequiredService<ILogger<BackgroundApplier>>()
        ));
        return services;
    }

    private static IServiceCollection AddSharedServices(
        this IServiceCollection services,
        IDictionary<string, object> store
    )
    {
        services.AddSingleton(new VersionCacheSettings(store));
        services.AddSingleton(new NetworkSettings(store));
        services.AddSingleton<NetworkHttpClientFactory>();
        services.AddSingleton(new UnitSettings(store));
        services.AddSingleton<ThemeSettings>(_ => new ThemeSettings(store));
        services.AddSingleton<AppStrings>();
        services.AddSingleton<ByteFormatter>();
        services.AddSingleton<LauncherSettingsStore>(sp => new LauncherSettingsStore(
            AppPaths.SettingsFile,
            sp.GetRequiredService<ILogger<LauncherSettingsStore>>()
        ));
        return services;
    }

    private static IServiceCollection AddPlatformServices(this IServiceCollection services)
    {
        services.AddSingleton<ExternalLauncher>();
        services.AddSingleton<FilePickerService>();
        services.AddSingleton<IFilePickerService>(sp => sp.GetRequiredService<FilePickerService>());
        services.AddSingleton<BackdropSupport>();
        services.AddSingleton<IBackdropSupport>(sp => sp.GetRequiredService<BackdropSupport>());
        services.AddSingleton<ProcessRunner>();
        services.AddSingleton<StarDepotDownloaderLocator>();
        services.AddSingleton(sp => new TaskbarProgressService(
            WindowNative.GetWindowHandle(sp.GetRequiredService<MainWindow>()),
            sp.GetRequiredService<ILogger<TaskbarProgressService>>()
        ));
        return services;
    }

    private static IServiceCollection AddShellServices(this IServiceCollection services)
    {
        services.AddSingleton<NotificationService>();
        services.AddSingleton<INotificationService>(sp =>
            sp.GetRequiredService<NotificationService>()
        );
        services.AddSingleton<FrameNavigationService>();
        services.AddSingleton<INavigationService>(sp =>
            sp.GetRequiredService<FrameNavigationService>()
        );
        services.AddSingleton<HighContrastWatcher>();
        services.AddSingleton<AppRestarter>();
        return services;
    }

    private static IServiceCollection AddHomeFeature(this IServiceCollection services)
    {
        services.AddTransient<HomeViewModel>();
        return services;
    }

    private static IServiceCollection AddInstancesFeature(this IServiceCollection services)
    {
        services.AddSingleton<InstanceCatalog>(sp => new InstanceCatalog(
            AppPaths.InstancesDirectory,
            sp.GetRequiredService<ILogger<InstanceCatalog>>()
        ));
        services.AddSingleton<InstanceLauncher>();
        services.AddTransient<InstancesViewModel>();
        return services;
    }

    private static IServiceCollection AddDownloadFeature(this IServiceCollection services)
    {
        services.AddSingleton<GameVersionCatalog>();
        services.AddSingleton<SddClient>();
        services.AddSingleton<SteamLoginManager>();
        services.AddSingleton<DownloadCoordinator>();
        services.AddTransient<DownloadPageViewModel>();
        return services;
    }

    private static IServiceCollection AddAppearanceFeature(this IServiceCollection services)
    {
        services.AddSingleton<SystemFontCatalog>();
        services.AddSingleton<BackgroundImageStore>(_ => new BackgroundImageStore(
            AppPaths.BackgroundDirectory
        ));
        services.AddTransient<AppearanceViewModel>();
        return services;
    }

    private static IServiceCollection AddSettingsFeature(this IServiceCollection services)
    {
        services.AddTransient<NetworkViewModel>();
        services.AddTransient<OthersViewModel>();
        return services;
    }

    private static IServiceCollection AddAboutFeature(this IServiceCollection services)
    {
        services.AddSingleton<AppInstallerUpdateClient>(sp => new AppInstallerUpdateClient(
            AppInstallerUpdateClient.DefaultFeedBaseUrl,
            sp.GetRequiredService<NetworkSettings>(),
            sp.GetRequiredService<NetworkHttpClientFactory>(),
            sp.GetRequiredService<AppStrings>(),
            sp.GetRequiredService<ILogger<AppInstallerUpdateClient>>()
        ));
        services.AddSingleton<AppUpdater>();
        services.AddTransient<AboutViewModel>();
        return services;
    }
}
