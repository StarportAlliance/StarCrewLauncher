using System.Diagnostics.CodeAnalysis;
using StarportAlliance.StarCrewLauncher.Features.About;
using StarportAlliance.StarCrewLauncher.Features.Appearance;
using StarportAlliance.StarCrewLauncher.Features.Download;
using StarportAlliance.StarCrewLauncher.Features.Download.Models;
using StarportAlliance.StarCrewLauncher.Features.Instances;
using StarportAlliance.StarCrewLauncher.Features.Instances.Models;
using StarportAlliance.StarCrewLauncher.Platform;
using StarportAlliance.StarCrewLauncher.Platform.Models;
using StarportAlliance.StarCrewLauncher.Shell;

[assembly: SuppressMessage(
    "Maintainability",
    "CA1515:TypesCanBeMadeInternal",
    Justification = "XAML 编译器生成的 XamlTypeInfo.g.cs 将 App 声明为 public partial，代码隐藏必须与之保持一致。",
    Scope = "type",
    Target = "~T:StarportAlliance.StarCrewLauncher.App"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "外部背景图片可能损坏或权限变化，解码失败统一回退到其他背景。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Shell.BackgroundApplier.ApplyBackgroundImageAsync(System.Int32)"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "缩略图加载失败时留空，不影响背景本身。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Features.Appearance.BackgroundCardViewModel.UpdateThumbnailAsync"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "可选资源缺失时退回默认样式/空图标，不影响卡片生成。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Features.Download.DownloadBasePage.BuildVersionCard(StarportAlliance.StarCrewLauncher.Features.Download.Models.GameVersionEntry)"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "可选资源缺失时退回默认样式/空图标，不影响卡片生成。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Features.Instances.InstancesPage.BuildCard(StarportAlliance.StarCrewLauncher.Features.Instances.InstanceItemViewModel)"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "启动期任何异常都必须弹窗告知并退出，此时日志尚未初始化。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.App.#ctor"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "主窗口创建或激活失败时必须转入启动失败窗口并退出，不能留下无窗口进程。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.App.OnLaunched(Microsoft.UI.Xaml.LaunchActivatedEventArgs)"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "首次页面导航异常必须转入启动失败窗口并退出，不能留下未初始化主界面的窗口。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Shell.MainWindow.OnSplashExitStarted(System.Boolean)"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "Logo 预热失败时回退到原 URI 异步加载，不影响启动与页面功能。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.App.PrewarmAmongUsLogoAsync"
)]
[assembly: SuppressMessage(
    "Security",
    "CA5392:UseDefaultDllImportSearchPathsAttributeForPInvokes",
    Justification = "第三方包自带文件，无权修改；自有 P/Invoke 已全加 DefaultDllImportSearchPaths。",
    Scope = "member",
    Target = "~M:Microsoft.Windows.Foundation.UndockedRegFreeWinRTCS.NativeMethods.WindowsAppRuntime_EnsureIsLoaded~System.Int32"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "字体枚举失败等同于没有可选的系统字体，退回默认字体，不影响启动。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Features.Appearance.SystemFontCatalog.Enumerate~System.Collections.Generic.List{StarportAlliance.StarCrewLauncher.Features.Appearance.Models.FontOption}"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "Try-* 尽力语义：拉起异常转 error 回退，不崩。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Platform.ProcessStarter.TryStart(System.String,System.String,System.String@)~System.Boolean"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "注册表失败视为未安装，不影响主流程。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Platform.WindowsSteamEnvironment.ReadRegistrySteamPath(Microsoft.Win32.RegistryHive,System.String)~System.String"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "更新走尽力语义：异常转 Failed 回显，不崩 UI。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Features.About.AppUpdater.CheckOnlyAsync(System.Threading.CancellationToken)"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "同上：拉起系统安装程序异常同样转 Failed 回显。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Features.About.AppUpdater.OpenInstallerAsync(System.String,System.Threading.CancellationToken)"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "启动 exe 出错时转为失败结果，不崩。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Features.Instances.InstanceLauncher.LaunchAsync(StarportAlliance.StarCrewLauncher.Features.Instances.Models.GameInstance,System.Threading.CancellationToken)"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "打开文件夹失败时转通知，不崩。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Features.Instances.InstancesViewModel.OpenFolderAsync"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "远端目录拉取失败时回退缓存，全失败由 LoadAsync 抛异常提示。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Features.Download.GameVersionCatalog.TryFetchRemoteAsync(System.Threading.CancellationToken)"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "缓存读取失败视为无缓存，由 LoadAsync 抛异常提示。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Features.Download.GameVersionCatalog.TryReadCacheAsync(System.Threading.CancellationToken)"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "缓存写入失败时静默忽略，下次照常拉取。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Features.Download.GameVersionCatalog.TryWriteCacheAsync(System.String,System.Threading.CancellationToken)"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "缓存删除失败时静默忽略，禁用缓存后不会再读取。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Features.Download.GameVersionCatalog.ClearCache"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "下载失败时转失败结果回显，不崩。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Features.Download.DownloadCoordinator.InstallAsync(System.String,StarportAlliance.StarCrewLauncher.Features.Download.Models.GameVersionEntry,System.IProgress{StarportAlliance.StarCrewLauncher.Features.Download.Models.DownloadProgressInfo},System.Threading.CancellationToken)"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "临时目录清理失败不影响主流程。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Features.Download.SteamLoginManager.TryDeleteTempDirectory(System.String)"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "版本列表加载失败时转空列表与状态提示，不崩。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Features.Download.DownloadPageViewModel.LoadVersionsAsync(System.Boolean)"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "外部进程执行失败时转失败结果，不崩。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Platform.ProcessRunner.RunAsync(StarportAlliance.StarCrewLauncher.Platform.Models.ExecutableCommand,System.IProgress{System.String},System.Threading.CancellationToken)"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "启动失败窗口创建失败时回退系统任务对话框，避免二次崩溃。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.App.ShowStartupFailure(System.Exception)"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "剪贴板不可用时静默忽略，保持弹窗打开。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Shell.Dialogs.StartupFailureWindow.OnCopyClicked(System.Object,Microsoft.UI.Xaml.RoutedEventArgs)"
)]
[assembly: SuppressMessage(
    "Reliability",
    "CA2000:DisposeObjectsBeforeLosingScope",
    Justification = "SocketsHttpHandler 的所有权移交给 HttpClient 并随其释放，分析器不识别这种移交。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Shared.Services.NetworkHttpClientFactory.CreateClient"
)]
[assembly: SuppressMessage(
    "Design",
    "CA1031:DoNotCatchGeneralExceptionTypes",
    Justification = "XAML 事件回调的未处理异常会被 WinUI 转为 Stowed Exception 直接终止进程，记录日志并提示失败以保持应用可用。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Features.Instances.InstanceDetailPage.SectionNav_ItemInvoked(Microsoft.UI.Xaml.Controls.NavigationView,Microsoft.UI.Xaml.Controls.NavigationViewItemInvokedEventArgs)"
)]
[assembly: SuppressMessage(
    "Security",
    "CA2100:ReviewSqlQueriesForSecurityVulnerabilities",
    Justification = "仅内部调用，传入均为代码内固定 SQL 字面量，用户数据一律通过命令参数绑定。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Features.Instances.InstanceCatalog.ExecuteNonQuery(Microsoft.Data.Sqlite.SqliteConnection,Microsoft.Data.Sqlite.SqliteTransaction,System.String)"
)]
[assembly: SuppressMessage(
    "Security",
    "CA2100:ReviewSqlQueriesForSecurityVulnerabilities",
    Justification = "仅内部调用，传入均为代码内固定 SQL 字面量，无外部输入拼入 SQL。",
    Scope = "member",
    Target = "~M:StarportAlliance.StarCrewLauncher.Features.Instances.InstanceCatalog.ExecuteScalar(Microsoft.Data.Sqlite.SqliteConnection,Microsoft.Data.Sqlite.SqliteTransaction,System.String)"
)]
