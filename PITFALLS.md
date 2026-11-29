# 已知坑与契约

改代码前读本文件。这里只收两类东西：签名与命名看不出来、写错会静默坏掉的行为，
以及契约里的 null / 失败 / 范围语义。代码里禁止写注释，门禁会拒绝。

## 构建与门禁

- MSIX 不支持 `zh-Hans-CN`：`DefaultLanguage` 必须留 `zh-Hans`，真实默认语言由 `RealDefaultLanguage`
  和 `ForceDefaultResourceLanguage` target 转写；`VerifyDefaultResourceLanguage` 会校验，改坏直接构建失败。
- `CA1812` 全局关闭是因为服务由 DI 容器实例化，静态分析看不到调用点；`CA2007`/`CA1848`/`CA1873` 同理。
- `check.bat` 顺序固定：先 `dotnet restore` 再 `dotnet format`。没还原时 `Frame.Navigated += ...`
  绑不出委托，IDE0060 会把事件处理器的 `sender` 误报成未用参数。
- VS 资源编辑器每次保存 `.resw` 都会重写 `Microsoft ResX Schema` 头部注释，没有开关能关；
  `check-comments.ps1` 只豁免这段机器生成的固定块，手工注释仍会被拦截。

## WinUI / XAML 平台行为

### 资源与主题（MainWindow、App.xaml）

- `ThemeResource` 不会刷新已创建的元素：改字体、改强调色都要自己遍历视觉树改本地值，
  或强制切一次 `RequestedTheme` 让子树重新解析。同一轮内切回不产生中间渲染，按帧合并，
  否则拖拽取色会反复全树重解析。
- 强调色写在 `Application.Resources` 顶层键覆盖主题字典，且只对当前生效主题写，切换主题时要重算。
- 默认强调色 `#1A83CB` 必须与 `App.xaml` 里 Light/Dark 主题字典的 `SystemAccentColor` 一致。
- 图标控件模板内部有 `TextBlock`，覆盖字体会让图标变成文字；`InfoBar` 等模板用符号字体画图标，
  只能对符号字体跳过。字体已卸载时要回退默认并清记录。
- 字号整体 +1：150% 缩放下字形常落在半像素、灰边明显。字重样式是复刻 WinUI 排版后改的，
  WindowsAppSDK 升级时要复核。
- 深色下 `InfoBar` 默认背景接近透明，浮在背景图上会糊，要换成实色表面色。
- 关闭状态的 `InfoBar` 仍占外边距，收起时要连 `Visibility` 一起改。
- `Gallery` 的 Title–Subtitle 间距是 8，`LeftHeader` 到 `Subtitle` 之间默认多出 14 的内边距。
- `InfoBadge.Value` 只接受 `Int32`；文本标签走 `FrameworkElement.Tag`，默认模板只渲染 Value，
  因此要换成 `ContentPresenter`。
- Mica 需要 Win11，不支持时回退图片；自定义背景图片文件失联时回退 Mica；解码失败统一按约定回退。
- 背景亚克力只为图片背景压住内容页，Mica 与纯色直接显示背景；背景设置变化时跳过淡入，否则会露出原图。
- 侧栏遮罩用独立的 `Border` 层而不是 `NavigationViewExpandedPaneBackground`：后者在模板里按
  `ThemeResource` 解析，运行时改值要整树重刷主题；独立层只切 `Visibility`，主题画刷也会自动跟随。
  展开侧栏时必须隐藏遮罩层，否则与窗格默认亚克力叠加，左侧 48px 会明显更深；`ThemeShadow` 还要
  配合 `Translation` 的 Z 轴抬升才会投出阴影。遮罩默认紧贴窗口，描边只能用 `0,0,1,0`：
  `ButtonBorderBrushPointerOver` 是半透明渐变，四条边都画时贴窗口的左/上/下边会透出背景，看起来像
  遮罩与窗口之间有一条缝；关闭 `SidebarMaskTightToWindow` 时故意恢复四边 `1` 的留缝观感。

### 窗口与输入（MainWindow）

- 没有独立标题栏：`NavigationView` 横跨整窗，应用标题放 `PaneHeader`（紧凑态由模板自动隐藏），
  内容区靠 `Margin="0,48,0,0"` 让出顶部；拖动区是根层透明的 `AppTitleBar`，
  左边界必须等于 `CompactPaneLength`，否则会盖住侧栏的返回/汉堡按钮。
- `PaneHeader` 靠 `Margin="8,-80,0,0"` 上移到返回键那一行；`VerticalAlignment="Center"` 下负边距
  只位移一半，且该值依赖返回键行固定存在（`IsBackButtonVisible="Visible"`），隐藏返回键会让标题移出窗口。
- 最小窗口尺寸是物理像素，不随 DPI 缩放。
- 首屏要等 `Frame` 进视觉树再 `Navigate`，构造器里导航会被静默丢弃。
- 桌面端没有 `CoreWindow`，`FocusManager.GetFocusedElement()` 不带 `XamlRoot` 恒为 `null`。
- `FocusState.Programmatic` 会在键盘输入后被强制改写成 `Keyboard`，所以用 `Pointer`。
- 输入框失焦只在窗口根节点统一处理（逐页挂 KeyDown 已多次回归），并要 `handledEventsToo`；
  鼠标松开时 `TextBox` 会经 TSF/RichEdit 把焦点抢回去，需要再兜一次；点击位置仍属于该控件自身时不抢焦点。
- 最小化时 `Activate` 不会还原，要先还原；`Activate` 只做 ShowWindow/SetActiveWindow 不置前，
  需要显式 `SetForegroundWindow`。
- 高对比度：`AccessibilitySettings.HighContrastChanged` 在 Win32 下不触发，改由窗口的 `WM_THEMECHANGED` 驱动。
- 安装详情（`NavigationTarget.Install`）是下载页的二级页面，侧栏本来就停在上面，再导航反而回到上级页面，要忽略。
- `x:Bind` 默认 OneTime，切换语言需重启应用。

### 对话框与控件

- 代码创建的 `ContentDialog` 必须显式指定默认样式，否则模板不展开、入场动画丢失
  （microsoft-ui-xaml#8476）。
- `NumberBox` 清空时给 `NaN`：视图模型里对应属性保持 `double` 同型，`NaN` 视为未提交，
  落库前取整并夹取；失焦时才把空输入判为 `NaN` 并把显示值拉回已保存值。
- `TASKDIALOGCONFIG` 等 Win32 结构体在 SDK 里由 `pshpack1.h` 包裹，x64 下是 160 字节；
  `StructLayout` 必须 `Pack = 1`，否则 `E_INVALIDARG`。
- 切换动画未结束就弹对话框，观感会和转场重叠，要等动画结束。

## 契约语义

### IThemeSettings / ThemeSettings

- `DisplayFont == null` 跟随系统默认字体；`LightAccentColor`/`DarkAccentColor == null` 用内置默认色；
  `SolidBackgroundColor == null` 表示尚未自定义过；`SolidBackgroundFollowsTheme == false` 时才用
  `SolidBackgroundColor`；`BackgroundImagePath == null` 表示未导入过自定义图片；
  `BuiltInBackgroundId == null` 用默认内置背景图；`UseCustomBackgroundImage == false` 时用内置背景图。
- `ScrimTintOpacity` 是图片背景在非主页的亚克力着色不透明度，0（只保留模糊）到 1（完全不透明）。
- `SidebarMask` 为 `true` 时侧栏紧凑条覆盖亚克力遮罩；只是视觉效果，不改变背景类型。
- `SidebarMaskTightToWindow` 默认 `true`，只控制遮罩是否贴齐窗口边缘；`false` 时四边描边留缝。
- 六个 `*Changed` 事件只在真的发生变更时触发。
- 选回默认色等同于未自定义（存 `null`），否则会出现“颜色没变但重置按钮亮着”。
- 旧数据迁移：只有图片路径时，有路径即视为正在使用自定义图片；只有自定义色时，有自定义色即视为不再跟随主题。
- 重置纯色时保留取色器当前颜色，避免把透明色反写回设置。

### IGameVersionCatalog / GameVersionCatalog

- 缓存未过期不发网络请求；`forceRefresh` 下远端失败仍回退到过期缓存；`MaxAgeHours == 0` 时禁用缓存，
  始终请求远端且不读不写缓存文件；既无缓存又无远端数据时抛 `InvalidOperationException`。
- 远端返回空列表不覆盖本地可用缓存。
- 删除、写入缓存失败都静默忽略，不影响正常拉取。
- `WrittenAt` 是数据对应的缓存时间（UTC），远端成功时为写入时刻。

### IInstanceCatalog / InstanceCatalog

- 实例根下的直接子目录只有在存在 `SCL/instance.json` 时才算实例；缺少元数据的目录直接忽略，
  元数据解析失败或字段非法列为 `InvalidMetadata`，缺 `Among Us.exe` 列为 `MissingExecutable`，后两者都不可启动。
- `Name` 永远由目录名重建，不持久化；重命名等于 `Directory.Move`，目录被游戏占用时会抛 IO 异常，
  调用方提示失败并保持原状。
- 安装先写到 `<根>/.staging/<名>`，写完元数据后同盘 `Directory.Move` 到 `<根>/<名>`；
  `.staging` 在启动时整体清理，因此不能把 staging 移到实例根以外，跨卷 Move 会失败。
- `UpdateLastLaunched` 写实例内 `SCL/instance.json`，是尽力语义：失败不影响启动结果。
- `Delete` 递归删除实例目录，没有“仅从列表移除”的状态。

### ILauncherSettingsStore / LauncherSettingsStore

- `settings.json` 位于 LocalState，只存 `SteamAccountName` 与 `LastInstanceName`；
  后者按目录名匹配，失效时首页回退到第一个实例。
- 文件损坏时备份为 `.bak` 并回退空设置；`Save` 失败返回 `false` 并保留原文件。

### AppPaths 目录布局

- 实例根：`%LOCALAPPDATA%\StarportAlliance\StarCrewLauncher\Instances`，卸载不会删除。
- LocalState：`settings.json`、`Sdd/account.config`、`Background/`、`Logs/`，MSIX 卸载会清空。
- LocalCache：`Catalog/` 版本目录缓存。
- 实例内部只有 `SCL/` 是启动器写入点，元数据之外的文件都属于游戏本身。

### IBackgroundImageStore

- `ImportAsync` 只接受 PNG、JPG/JPEG、BMP，读写失败抛 IO 异常；`Delete` 删除失败忽略。
- 删不掉的副本只会成为孤儿文件，下次导入时整体清理。

### ISddClient / SddClient

- 走 `--json` NDJSON 协议；非 JSON 行（trace 等）直接忽略。
- `GetAuthStatusAsync` 的 `online` 为 true 时通过 Steam 在线校验，结论按设置缓存。超时、连接失败等
  无结论情况返回 `Checked == false`；明确鉴权失败返回 `Checked == true`、`HasCredentials == false`。
- `LoginWithQrAsync` 只在拿到凭据后返回，但二维码要在登录进程运行期间逐行上报，不能等进程结束；
  登录进程要等用户扫码才退出。
- `DownloadAsync` 的 start 事件先报告一次 0% 与总大小；`Percent` 是 0-100。
- `SddQrCode.Rows` 每行由 `'0'/'1'` 组成，且已含 4 模块静区，渲染时要裁掉，否则二维码被白边压缩。
- 登出时凭证文件删不掉不影响内存中的登出状态。
- 输出含账号名与二维码，落盘前必须过 `LogRedaction`。

### 下载收尾（DownloadCoordinator）

- 安装失败或取消后删除工作目录失败静默忽略：残留的只是临时工作目录，不影响已落盘的实例记录。

### ProcessRunner

- 进程退出后读取任务会读到 EOF，必须 `await` 两个 pump 才不丢行；宽限期结束仍未退出才强杀。
- 取消时读取随之中断；进程已退出并释放流时抛的异常要吞掉。

### IUpdateClient / AppInstallerUpdateClient

- 更新源是 `https://asset.stcrew.app/launcher/msix/{x64|arm64}.appinstaller`；应用内只读取清单版本并调起系统 App Installer，不负责下载与安装。
- `CurrentVersion` 直接来自包清单，始终有值；开发部署的版本号是清单里的 `0.0.0.0`。
- `CheckForUpdatesAsync` 无新版本返回 `null`；超时抛 `TimeoutException`，由 `AppUpdater` 转 `Failed`。
- 只有经 `.appinstaller` 安装的副本才会被 App Installer 自动更新；直接安装 `.msix` 的副本不会自动更新。
- `ms-appinstaller:` 协议可能被组策略禁用，拉起失败会以通知回显。
- MSIX 更新是整包替换，没有增量下载。

### MSIX 打包

- 项目固定 `WindowsPackageType=MSIX`；Visual Studio 通过 `Properties/launchSettings.json`
  的 `MsixPackage` 配置部署并启动，直接运行 `bin` 下的 exe 会因没有包标识而启动失败。
- 清单里的 Publisher 必须与签名证书 Subject 完全一致（当前 `CN=Starport Alliance`），改名会让已装副本无法升级。
- 包内 LocalState 在卸载时被删除：游戏实例、缓存、SDD 账号与背景图必须留在
  `%LOCALAPPDATA%\StarportAlliance`，只有设置与日志进 LocalState。
- 设置一律存包内 LocalState（`ApplicationData.GetDefault()`），不再有未打包分支。
- 自签名证书未装入受信任根时构建会给 APPX0105/APPX0107 警告，但签名仍会生成；用户首次安装需从
  MSIX 属性 → 数字签名 → 详细信息 → 查看证书中自行安装证书。
- `.msix` 约 100 MB，超出 Cloudflare Pages 单文件 25 MiB 限制；安装包放 GitHub Release，
  `.appinstaller` 留在 `asset.stcrew.app`。
- ARM64 打包：`pack.bat <版本> win-arm64`，`pack.ps1` 会传 `Platform=ARM64`。

### 导航（FrameNavigationService）

- 重复导航到当前目标按帧去重。
- 目标在设置分区内但人还在设置页外时，记住目标分区并先落到设置主页，由设置页加载后补导航；
  `TakePendingSection` 取走后清空，没有目标返回 `null`；待进入分区只在离开设置时作废。

### 下载页（DownloadPageViewModel）

- `SelectVersion` 未登录时不准备参数并返回 `false`，调用方引导登录。
- `ValidateSessionAsync` 已有校验在飞时复用其结果，不并发发起；完成后清缓存，下次进入重新校验。
- `CancelSessionCheck` 避免结果在提示弹出后回写账号。
- `ConsumeLoginExpiredPrompt` 一次性取走“登录已过期”标记，过期文案只用于过期后的首次提示。

### 设置项范围

- `ILoggingSettings.RetentionDays` 最小 1；`Enabled == false` 时不产生任何日志文件。
- `IVersionCacheSettings.MaxAgeHours` 0-720；`INetworkSettings.AuthCacheSeconds` 0-86400，
  两者为 0 都表示禁用缓存。
- `INetworkSettings.TimeoutSeconds` 1-30，只作用于短请求，下载与扫码登录不受影响。

### 其他接口

- `INotificationService.Notify` 的 `message` 可为 `null`，`action` 为 `null` 不显示按钮；
  界面层订阅 `Requested` 弹 Toast。
- `IFilePickerService.AttachHostWindow` 必须先挂宿主窗口句柄，否则选择框不弹在当前窗口前；
  `PickBackgroundImageAsync` 取消返回 `null`。
- `ISteamEnvironment.GetRegistrySteamPaths` 返回候选路径，可能为 `null` 或空字符串。
- `IProcessStarter.TryStart` 用 `out error` 返回失败原因，不抛异常。
- `FontOption.FamilyName == null` 表示跟随系统默认字体。
- `ISystemFontCatalog.GetFonts` 只枚举含中文字形的字体族（默认界面语言是简体中文），按显示名排序；
  单个字体族读取失败跳过，整体枚举失败等同没有可选字体。
- `LogRedaction.MaskAccountName`：长度 ≥6 保留前 3 后 2，1~5 保留首尾各 1，其余星号。
- `StarDepotDownloaderLocator.Find` 在文件缺失（安装不完整、被杀软隔离）时抛 `FileNotFoundException`。
- `HexColorConverter` 无法解析的颜色按透明处理。
