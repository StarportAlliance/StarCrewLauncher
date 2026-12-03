# 已知坑与契约

改代码前读本文件。这里只收两类东西：签名与命名看不出来、写错会静默坏掉的行为，
以及契约里的 null / 失败 / 范围语义。代码里禁止写注释，门禁会拒绝。

## 构建与门禁

- MSIX 不支持 `zh-Hans-CN`：`DefaultLanguage` 必须留 `zh-Hans`，真实默认语言由 `RealDefaultLanguage`
  和 `ForceDefaultResourceLanguage` target 转写；`VerifyDefaultResourceLanguage` 会校验，改坏直接构建失败。
- `CA1812` 全局关闭是因为服务由 DI 容器实例化，静态分析看不到调用点；`CA2007`/`CA1848`/`CA1873`
  按项目取舍关闭（见 `.editorconfig`）。
- `format.bat` 顺序固定：`dotnet restore` 必须排在 `dotnet format` 之前。没还原时 `Frame.Navigated += ...`
  绑不出委托，IDE0060 会把事件处理器的 `sender` 误报成未用参数。
- WinUI 的 XAML 编译管线刻意不可增量：`MarkupCompilePass1/Pass2` 没有 `Inputs/Outputs`，
  `XamlPreCompile` 的 `Outputs` 含 `$(NonExistentFile)`，所以每次构建都重跑，且 `XamlCompiler.exe`
  是进程外单线程 net472 进程（构建时 CPU 占用低属正常）。`check.bat` 因此去掉独立的
  `dotnet format style`（同样是全量分析，白跑一遍构建），样式仍由构建的
  `EnforceCodeStyleInBuild` + `TreatWarningsAsErrors` 拦截，CI 保留完整风格检查。
- `Shell/` 下的窗口、主题、背景、输入和通知服务会在 `MainWindow.Closed` 统一解绑；新增服务必须提供 `Detach`。
- VS 资源编辑器每次保存 `.resw` 都会重写 `Microsoft ResX Schema` 头部注释，没有开关能关；
  `check-comments.ps1` 只豁免这段机器生成的固定块，手工注释仍会被拦截。

## WinUI / XAML 平台行为

### 资源与主题（Shell/ThemeApplier、App.xaml）

- `ThemeResource` 不会刷新已创建的元素：改字体、改强调色都要自己遍历视觉树改本地值，
  或强制切一次 `RequestedTheme` 让子树重新解析。同一轮内切回不产生中间渲染，按帧合并，
  否则拖拽取色会反复全树重解析。
- 强调色写在 `Application.Resources` 顶层键覆盖主题字典，且只对当前生效主题写，切换主题时要重算。
- 默认强调色 `AccentPalette.DefaultLight`/`DefaultDark`（当前 `#1A83CB`/`#8ED1FF`）必须与 `App.xaml`
  里对应主题字典的 `SystemAccentColor` 一致。
- 图标控件模板内部有 `TextBlock`，覆盖字体会让图标变成文字；`InfoBar` 等模板用符号字体画图标，
  只能对符号字体跳过。字体已卸载时要回退默认并清记录。
- 字号相对 WinUI 默认多数 +1（Title 到 30，BodyLarge 保持 18）：150% 缩放下字形常落在半像素、
  灰边明显。字重样式是复刻 WinUI 排版后改的，WindowsAppSDK 升级时要复核。
- 深色下 `InfoBar` 默认背景接近透明，浮在背景图上会糊，要换成实色表面色。
- 关闭状态的 `InfoBar` 仍占外边距，收起时要连 `Visibility` 一起改。
- `InfoBar.Opened` 只在 `MUX_PRERELEASE` 构建里触发，发行包收不到；开场动画要监听
  `InfoBar.IsOpenProperty` 的 `RegisterPropertyChangedCallback`，`Closing` 不受影响。
- `Message` 与 `IsOpen` 绑同一校验结果时，退场先更新 `Message` 再切 `IsOpen`：`Closing` 里
  `Message` 已被清空，退场动画要用缓存的上一条文案回填，否则文字会比动画先消失。
- `Gallery` 的 Title–Subtitle 间距是 8，`LeftHeader` 到 `Subtitle` 之间默认多出 14 的内边距。
- `InfoBadge.Value` 只接受 `Int32`；文本标签走 `FrameworkElement.Tag`，默认模板只渲染 Value，
  因此要换成 `ContentPresenter`。
- Mica 需要 Win11，不支持时回退图片；自定义背景图片文件失联时回退 Mica；解码失败统一按约定回退。
- 背景亚克力只为图片背景压住内容页，Mica 与纯色直接显示背景；背景设置变化时跳过淡入，否则会露出原图。
- 侧栏遮罩用独立的 `Border` 层而不是 `NavigationViewExpandedPaneBackground`：后者在模板里按
  `ThemeResource` 解析，运行时改值要整树重刷主题；独立层只切 `Visibility`，主题画刷也会自动跟随。
  展开侧栏时必须隐藏遮罩层，否则与窗格默认亚克力叠加，左侧 48px 会明显更深；`ThemeShadow` 还要
  配合 `Translation` 的 Z 轴抬升才会投出阴影。遮罩默认紧贴窗口，描边只能画右侧（`0,0,2,0`）：
  `ButtonBorderBrushPointerOver` 是半透明渐变，四条边都画时贴窗口的左/上/下边会透出背景，看起来像
  遮罩与窗口之间有一条缝；关闭 `SidebarMaskTightToWindow` 时故意恢复四边 `2` 的留缝观感。
  遮罩与展开后的窗格必须共用 `SidebarPaneBrush` 这一个实例：收缩时由遮罩层绘制，展开时经
  `NavigationViewDefaultPaneBackground` 绘制，换画刷对象会让展开/收缩切换时颜色跳变。
  展开窗格无条件使用该画刷（与遮罩开关无关），画刷参数由 `ApplySidebarPaneBrush` 按明暗主题改属性
  （`TintOpacity=0`、明度 0.9/0.5）。不要改成主题字典里的画刷，`StaticResource` 引用拿到的是
  解析时的实例，换主题不会更新；高对比度下退化为不透明实色。
  遮罩层显隐要跟着窗格 `SplitView.PaneBackground` 是否透明走，而不是跟着 `IsPaneOpen`：收起动画里
  VSM 的属性 Setter 到过渡结束才把窗格背景换成透明，提前显示遮罩会与窗格画刷叠成两层亚克力，
  先变暗再恢复。兜底用 `SplitView.PaneClosed`。
  遮罩关闭时收起仍要先显示遮罩层：在窗格背景变透明的同一帧以 `Opacity=1` 接管（同画刷像素不变），
  再 180ms 渐隐到 0，否则最后那根 48px 亚克力柱会整块消失。渐隐期间 `PaneClosed` 等兜底回调会再次
  触发 `ApplySidebarMask`，要用“正在渐隐”标记放行，不能直接按 `IsPaneOpen` 重置。
- 主页组件遮罩是 `HomePage` 内的独立 `Border`（只盖实例标题按钮），启动按钮只加 `ThemeShadow`
  和 Z 轴抬升；`ThemeShadow` 必须配合 `Translation` 的 Z 轴才有阴影，关闭时把 Z 归零即可。帧回退会
  复用旧 `HomeViewModel` 参数，所以 `OnNavigatedTo` 里的 `Bindings.Update()` 和 `UpdateHomeMask()`
  必须保留，否则从设置页返回后开关不生效。

### 窗口与输入（Shell/WindowShellService、InputUnfocusService）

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
- `Frame` 默认模板只有 `ContentPresenter`，不裁剪内容：`SlideNavigationTransitionInfo` 的出场页会越过帧边界，
  盖在侧栏上方而不是收进侧栏。承载滑动转场的 `Frame` 都要开 `ui:UIElementExtensions.ClipToBounds`
  （`CommunityToolkit.WinUI.Extensions` 随 `Controls.Primitives` 传递引入，无需单独引用）。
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

### ThemeSettings

- `DisplayFont == null` 跟随系统默认字体；`LightAccentColor`/`DarkAccentColor == null` 用内置默认色；
  `SolidBackgroundColor == null` 表示尚未自定义过；`SolidBackgroundFollowsTheme == false` 时才用
  `SolidBackgroundColor`；`BackgroundImagePath == null` 表示未导入过自定义图片；
  `BuiltInBackgroundId == null` 用默认内置背景图；`UseCustomBackgroundImage == false` 时用内置背景图。
- `ScrimTintOpacity` 是图片背景在非主页的亚克力着色不透明度，0（只保留模糊）到 1（完全不透明）。
- `SidebarMask` 为 `true` 时侧栏紧凑条覆盖亚克力遮罩；展开窗格的画刷不受此开关影响。只是视觉效果，不改变背景类型。
- `SidebarMaskTightToWindow` 默认 `true`，只控制遮罩是否贴齐窗口边缘。
- `HomeComponentMask` 为 `true` 时主页实例标题按钮叠加亚克力遮罩、启动按钮投出阴影，只是视觉效果。
- 六个 `*Changed` 事件只在真的发生变更时触发。
- 选回默认色等同于未自定义（存 `null`），否则会出现“颜色没变但重置按钮亮着”。
- 旧数据迁移：只有图片路径时，有路径即视为正在使用自定义图片；只有自定义色时，有自定义色即视为不再跟随主题。
- 重置纯色时保留取色器当前颜色，避免把透明色反写回设置。

### GameVersionCatalog

- 缓存未过期不发网络请求；`forceRefresh` 下远端失败仍回退到过期缓存；`MaxAgeHours == 0` 时禁用缓存，
  始终请求远端且不读不写缓存文件；既无缓存又无远端数据时抛 `InvalidOperationException`。
- 远端返回空列表不覆盖本地可用缓存。
- 删除、写入缓存失败都静默忽略，不影响正常拉取。
- `WrittenAt` 是数据对应的缓存时间（UTC），远端成功时为写入时刻。
- `sizeBytes` 是版本的可选体积（字节）：缺省、`null` 或 `<= 0` 时下载页只显示发布时间，
  有值时按 1024 进制格式化为 MiB/GiB 附在发布时间后。

### InstanceCatalog

- 实例根下的直接子目录只有在存在 `SCL/instance.json` 时才算实例；缺少元数据的目录直接忽略，
  元数据解析失败或字段非法列为 `InvalidMetadata`，缺 `Among Us.exe` 列为 `MissingExecutable`，后两者都不可启动。
- `Name` 永远由目录名重建，不持久化；重命名等于 `Directory.Move`，目录被游戏占用时会抛 IO 异常，
  调用方提示失败并保持原状。
- 安装先写到 `<根>/.staging/<名>`，写完元数据后同盘 `Directory.Move` 到 `<根>/<名>`；
  `.staging` 在启动时整体清理，因此不能把 staging 移到实例根以外，跨卷 Move 会失败。
- `UpdateLastLaunched` 写实例内 `SCL/instance.json`，是尽力语义：失败不影响启动结果。
- `Delete` 递归删除实例目录，没有“仅从列表移除”的状态。

### LauncherSettingsStore

- `settings.json` 位于 LocalState，业务字段只有 `SteamAccountName` 与 `LastInstanceName`（另有格式版本 `Version`）；
  后者按目录名匹配，失效时首页回退到第一个实例。
- 文件损坏时备份为 `.bak` 并回退空设置；`Save` 失败返回 `false` 并保留原文件。

### AppPaths 目录布局

- 实例根：`%LOCALAPPDATA%\StarportAlliance\StarCrewLauncher\Instances`，卸载不会删除。
- LocalState：`settings.json`、`Sdd/`（`account.config` 与下载期按实例分的元数据）、`Background/`、`Logs/`，
  MSIX 卸载会清空。
- LocalCache：`Catalog/` 版本目录缓存。
- 实例内部常驻写入点只有 `SCL/`；下载期还会在实例内临时创建 `.StarDepotDownloader`。

### BackgroundImageStore

- `ImportAsync` 只接受 PNG、JPG/JPEG、BMP，读写失败抛 IO 异常；`Delete` 删除失败忽略。
- 删不掉的副本只会成为孤儿文件，下次导入时整体清理。

### SddClient

- 走 `--json` NDJSON 协议；非 JSON 行（trace 等）直接忽略。
- `GetAuthStatusAsync` 的 `online` 为 true 时通过 Steam 在线校验，结论按设置缓存。超时、连接失败等
  无结论情况返回 `Checked == false`；明确鉴权失败返回 `Checked == true`、`HasCredentials == false`。
- `LoginWithQrAsync` 只在拿到凭据后返回，但二维码要在登录进程运行期间逐行上报，不能等进程结束；
  登录进程要等用户扫码才退出。
- `DownloadAsync` 的 start 事件先报告一次 0% 与总大小；`Percent` 是 0-100。
- `DownloadAsync` 的 start/progress 事件必须经 `ProcessRunner` 实时输出回调解析，不能等进程结束后才读取 `OutputLines`。
- `SddQrCode.Rows` 每行由 `'0'/'1'` 组成，且已含 4 模块静区，渲染时要裁掉，否则二维码被白边压缩。
- 登出时凭证文件删不掉不影响内存中的登出状态。
- 日志里出现的账号名必须过 `LogRedaction`；二维码只进内存与界面，不落盘。

### 下载收尾（DownloadCoordinator）

- 下载完成后删除实例内的 `.StarDepotDownloader` 与 `Sdd/<实例>` 元数据目录，安装失败或取消后同样清理。
- 清理失败静默忽略：残留的只是临时工作目录，不影响已落盘的实例记录。

### ProcessRunner

- 进程退出后读取任务会读到 EOF，必须 `await` 两个 pump 才不丢行；取消时先强杀整棵进程树，再最多等 5 秒退出。
- 取消时读取随之中断；进程已退出并释放流时抛的异常要吞掉。

### AppInstallerUpdateClient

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
- 包内 LocalState/LocalCache 在卸载时被删除：只有游戏实例留在 `%LOCALAPPDATA%\StarportAlliance`；
  设置、SDD 账号、背景图、日志与版本缓存都在包内，卸载即丢失。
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

- `LoggingSettings.RetentionDays` 最小 1；`Enabled == false` 时不产生任何日志文件。
- `VersionCacheSettings.MaxAgeHours` 0-720；`NetworkSettings.AuthCacheSeconds` 0-86400，
  两者为 0 都表示禁用缓存。
- `NetworkSettings.TimeoutSeconds` 1-30，只作用于短请求，下载与扫码登录不受影响。

### 其他接口

- `INotificationService.Notify` 的 `message` 可为 `null`，`action` 为 `null` 时不显示按钮。
- `IFilePickerService.AttachHostWindow` 必须先挂宿主窗口句柄，否则选择框不弹在当前窗口前；
  `PickBackgroundImageAsync` 取消返回 `null`。
- `ProcessStarter.TryStart` 不抛异常，失败原因走 `out error`。
- `SystemFontCatalog.GetFonts` 只枚举含中文字形的字体族（默认界面语言是简体中文），按显示名排序；
  单个字体族读取失败跳过，整体枚举失败等同没有可选字体。
- `LogRedaction.MaskAccountName`：长度 ≥6 保留前 3 后 2，3~5 保留首尾各 1，≤2 全掩。
- `StarDepotDownloaderLocator.Find` 在文件缺失（安装不完整、被杀软隔离）时抛 `FileNotFoundException`。
