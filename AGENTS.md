# StarCrew Launcher — AGENTS.md

纯 AI 维护项目。本文件是 AI Agent 与人类维护者的共同约定，改代码前先读。

## 新克隆后手动操作（仅一次）

```powershell
dotnet tool restore
dotnet husky install
```

## 一键入口

| 入口         | 用途         |
| ------------ | ------------ |
| `check.bat`  | 本地全部门禁 |
| `format.bat` | 格式化代码   |
| `pack.bat`   | 打包 MSIX    |

## 新增代码铁律

- 业务类型默认 `internal`（CA1515）；XAML 代码隐藏类保持 `public`。
- 压制分析器一律登记到 `GlobalSuppressions.cs` 并写清理由，禁止散落 `#pragma`。
- `Shared` 不得依赖 `Features`、`Shell` 或 `Platform`；ViewModel 不得依赖 `Microsoft.UI.Xaml`。
- `Features` 可依赖 `Shared`、`Platform` 和 Shell 抽象/对话框，不得依赖其他功能的页面或 ViewModel。
- 仅 `INavigationService`、`INotificationService`、`IFilePickerService`、`IBackdropSupport` 保留接口；其他服务默认使用具体类型。
- 页面 `*.xaml.cs` 只放控件胶水（导航参数、对话框、卡片构建）；业务决策回视图模型。

## 架构与实现约定（单项目功能优先 + MVVM + DI）

```
StarportAlliance.StarCrewLauncher/
├─ App.xaml(.cs)
├─ Composition/          ← DI 分组注册
├─ Shared/               ← 跨功能模型、设置、主题、基础服务与边界抽象
├─ Shell/                ← MainWindow、导航、通知和窗口视觉协调服务
├─ Features/
│  ├─ Home/
│  ├─ Instances/
│  ├─ Download/
│  ├─ Appearance/
│  ├─ Settings/
│  └─ About/
├─ Platform/             ← Windows、WinUI、进程与文件选择器适配
├─ Markup/
└─ Strings/
```

- 一个功能的页面、ViewModel、业务服务和模型就近放在 `Features/<Feature>`，不要回到全局技术目录。
- 组合根入口在 `App`，具体注册在 `Composition/ServiceCollectionExtensions.cs`；业务依赖一律构造注入，页面代码隐藏只经 `App.Services` 取界面层基础件。
- `Shell` 是唯一允许直接引用全部页面和 ViewModel 的组合层；`MainWindow` 只保留 XAML 胶水、导航事件转发和 Shell 服务挂载，不承载主题、背景、输入、Toast 等协调状态机。
- 视图模型用 CommunityToolkit.Mvvm：`[ObservableProperty]` 一律用 partial 属性写法，命令用 `[RelayCommand]`。
- 页面导航一律走 `INavigationService`（`NavigationTarget` 枚举），页面间不得互相 new；重复导航到当前目标由导航服务按帧去重。
- 用户提示一律经 `INotificationService` 发应用内通知，视图模型不直接接触 UI。
- XAML 绑定只用 `x:Bind`：页面在 `OnNavigatedTo` 里把导航参数赋给 `ViewModel` 属性，随后调用 `Bindings.Update()`。
- 对话框等离不开 UI 的交互留在代码隐藏；决策逻辑必须回视图模型（代码隐藏保持空壳）。
- 客户可见文案一律放 resw（启动失败兜底弹窗、日志与开发期异常消息除外）；XAML 统一用 `{x:Bind i18n:Loc.Get('Key')}` 引用。

## UI / UX 设计规范

- 除非另有要求或是大批量的重复数据，否则所有的 `SettingsCard` / `SettingsExpander` 都必须添加适当的 HeaderIcon，可点击的 Card 还必须要额外添加 ActionIcon。
  - `SettingsExpander` 的 Item 例外，其不应添加 HeaderIcon。
- 页面标题按布局分为两种写法：
  - 单栏布局（内容区以 `MaxWidth="1000"` 居中）：标题与内容共用同一水平容器，即外层 `Grid Padding="24,0,24,0"` 内套 `MaxWidth="1000"`。
  - 双栏布局（左侧分区导航 + 右侧内容）：标题用 `Margin="24,16,24,12"` 贴整页左侧、横跨两栏上方，不参与内容居中。

## 注释与文档

- 代码与资源文件**禁止任何注释**。CI 机械拦截（除特定机械工具生成的固定注释），加了注释直接失败。
- [PITFALLS.md](PITFALLS.md) 是项目内记录开发中的真实踩坑记录文档，记录了反复回归/多次更改后才真正找到根因的错误，改代码前必读。
  - 禁止未经允许的情况下修改该文档，在遇到符合上述情况的坑时需明确请求用户是否要记录到该文档。