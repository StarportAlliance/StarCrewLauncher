using System.Diagnostics.CodeAnalysis;
using StarportAlliance.StarCrewLauncher.Features.About;
using StarportAlliance.StarCrewLauncher.Features.Appearance;
using StarportAlliance.StarCrewLauncher.Features.Appearance.Models;
using StarportAlliance.StarCrewLauncher.Features.Download;
using StarportAlliance.StarCrewLauncher.Features.Download.Models;
using StarportAlliance.StarCrewLauncher.Features.Home;
using StarportAlliance.StarCrewLauncher.Features.Instances;
using StarportAlliance.StarCrewLauncher.Features.Instances.Models;
using StarportAlliance.StarCrewLauncher.Features.Settings;
using StarportAlliance.StarCrewLauncher.Platform;
using StarportAlliance.StarCrewLauncher.Platform.Models;
using StarportAlliance.StarCrewLauncher.Shell;

[assembly: SuppressMessage(
    "Maintainability",
    "CA1515:TypesCanBeMadeInternal",
    Justification = "XAML 代码隐藏类按 WinUI 约定保持 public。",
    Scope = "type",
    Target = "~T:StarportAlliance.StarCrewLauncher.App"
)]
[assembly: SuppressMessage(
    "Maintainability",
    "CA1515:TypesCanBeMadeInternal",
    Justification = "同上：XAML 代码隐藏类保持 public。",
    Scope = "type",
    Target = "~T:StarportAlliance.StarCrewLauncher.Shell.MainWindow"
)]
[assembly: SuppressMessage(
    "Maintainability",
    "CA1515:TypesCanBeMadeInternal",
    Justification = "同上：XAML 代码隐藏类保持 public。",
    Scope = "type",
    Target = "~T:StarportAlliance.StarCrewLauncher.Features.Settings.SettingsPage"
)]
[assembly: SuppressMessage(
    "Maintainability",
    "CA1515:TypesCanBeMadeInternal",
    Justification = "同上：XAML 代码隐藏类保持 public。",
    Scope = "type",
    Target = "~T:StarportAlliance.StarCrewLauncher.Features.Appearance.AppearancePage"
)]
[assembly: SuppressMessage(
    "Maintainability",
    "CA1515:TypesCanBeMadeInternal",
    Justification = "同上：XAML 代码隐藏类保持 public。",
    Scope = "type",
    Target = "~T:StarportAlliance.StarCrewLauncher.Features.Settings.OthersPage"
)]
[assembly: SuppressMessage(
    "Maintainability",
    "CA1515:TypesCanBeMadeInternal",
    Justification = "同上：XAML 代码隐藏类保持 public。",
    Scope = "type",
    Target = "~T:StarportAlliance.StarCrewLauncher.Features.About.AboutPage"
)]
[assembly: SuppressMessage(
    "Maintainability",
    "CA1515:TypesCanBeMadeInternal",
    Justification = "同上：XAML 代码隐藏类保持 public。",
    Scope = "type",
    Target = "~T:StarportAlliance.StarCrewLauncher.Features.Home.HomePage"
)]
[assembly: SuppressMessage(
    "Maintainability",
    "CA1515:TypesCanBeMadeInternal",
    Justification = "同上：XAML 代码隐藏类保持 public。",
    Scope = "type",
    Target = "~T:StarportAlliance.StarCrewLauncher.Features.Instances.InstancesPage"
)]
[assembly: SuppressMessage(
    "Maintainability",
    "CA1515:TypesCanBeMadeInternal",
    Justification = "同上：XAML 代码隐藏类保持 public。",
    Scope = "type",
    Target = "~T:StarportAlliance.StarCrewLauncher.Features.Instances.InstanceDetailPage"
)]
[assembly: SuppressMessage(
    "Maintainability",
    "CA1515:TypesCanBeMadeInternal",
    Justification = "同上：XAML 代码隐藏类保持 public。",
    Scope = "type",
    Target = "~T:StarportAlliance.StarCrewLauncher.Features.Download.DownloadPage"
)]
[assembly: SuppressMessage(
    "Maintainability",
    "CA1515:TypesCanBeMadeInternal",
    Justification = "同上：XAML 代码隐藏类保持 public。",
    Scope = "type",
    Target = "~T:StarportAlliance.StarCrewLauncher.Features.Download.DownloadBasePage"
)]
[assembly: SuppressMessage(
    "Maintainability",
    "CA1515:TypesCanBeMadeInternal",
    Justification = "同上：XAML 代码隐藏类保持 public。",
    Scope = "type",
    Target = "~T:StarportAlliance.StarCrewLauncher.Features.Download.DownloadAccountPage"
)]
[assembly: SuppressMessage(
    "Maintainability",
    "CA1515:TypesCanBeMadeInternal",
    Justification = "同上：XAML 代码隐藏类保持 public。",
    Scope = "type",
    Target = "~T:StarportAlliance.StarCrewLauncher.Features.Download.DownloadInstallPage"
)]
[assembly: SuppressMessage(
    "Maintainability",
    "CA1515:TypesCanBeMadeInternal",
    Justification = "XAML 资源需要实例化，类型必须 public。",
    Scope = "type",
    Target = "~T:StarportAlliance.StarCrewLauncher.Features.Appearance.HexColorConverter"
)]
[assembly: SuppressMessage(
    "Maintainability",
    "CA1515:TypesCanBeMadeInternal",
    Justification = "XAML 资源需要实例化，类型必须 public。",
    Scope = "type",
    Target = "~T:StarportAlliance.StarCrewLauncher.Features.Appearance.TintOpacityPercentConverter"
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
    Target = "~M:StarportAlliance.StarCrewLauncher.Features.Appearance.CustomBackgroundImageCardViewModel.UpdateThumbnailAsync"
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
    "Maintainability",
    "CA1515:TypesCanBeMadeInternal",
    Justification = "XAML 的 x:DataType 需要 public。",
    Scope = "type",
    Target = "~T:StarportAlliance.StarCrewLauncher.Features.Appearance.Models.FontOption"
)]
[assembly: SuppressMessage(
    "Maintainability",
    "CA1515:TypesCanBeMadeInternal",
    Justification = "XAML 的 x:DataType 需要 public。",
    Scope = "type",
    Target = "~T:StarportAlliance.StarCrewLauncher.Features.Appearance.BuiltInBackgroundOptionViewModel"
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
