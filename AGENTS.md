# StarCrew Launcher — AGENTS.md

纯 AI 维护项目。本文件是 AI Agent 与人类维护者的共同约定，改代码前先读；
平台坑与接口契约集中记录在 `PITFALLS.md`。

## 新克隆后手动操作（仅一次）

```powershell
dotnet tool restore
dotnet husky install
```

发行签名（仅一次）：生成与清单 Publisher 一致的自签名证书，`pack.bat` 会在
`.certs\StarCrewLauncher.pfx` 读取，密码来自 `SCL_CERT_PASSWORD` 或交互输入。

```powershell
$cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject "CN=Starport Alliance" -FriendlyName "StarCrewLauncher" -CertStoreLocation Cert:\CurrentUser\My -KeyExportPolicy Exportable -NotAfter (Get-Date).AddYears(10)
New-Item -ItemType Directory -Force .certs | Out-Null
Export-PfxCertificate -Cert $cert -FilePath .certs\StarCrewLauncher.pfx -Password (Read-Host -AsSecureString "PFX password")
Remove-Item "Cert:\CurrentUser\My\$($cert.Thumbprint)"
```

## 一键入口

| 入口         | 用途                                                      |
| ------------ | --------------------------------------------------------- |
| `check.bat`  | 唯一入口，本地全部门禁：排版 → 风格 → 构建（与 CI 同构）  |
| `format.bat` | 一键执行格式化：CSharpier 排版 → dotnet format 修风格      |
| `pack.bat`   | 一键打包：发布 → MSIX 打包 + 签名 + `.appinstaller`（用法：`pack.bat <版本> [rid] [cert.pfx]`） |

推送前必须 `check.bat` 全绿。husky 的 pre-push 会跑同一套门禁，
但仅当本批待推送提交涉及代码/构建文件时才触发；
纯文档、图片等杂项推送直接跳过以保速度，推送后由 CI 兜底。

## 新增代码铁律

- 业务类型默认 `internal`（CA1515）；XAML 代码隐藏类保持 `public`。
- 压制分析器一律登记到 `GlobalSuppressions.cs` 并写清理由，禁止散落 `#pragma`。
- `Services`/`ViewModels` 不得依赖 `Microsoft.UI.Xaml`；`Models` 不得依赖 `Services`/`ViewModels`；
  `Services` 不得依赖 `ViewModels`。
- `*.xaml.cs` 只留 MVVM 空壳：UI 逻辑不要往里面加。

## 架构与实现约定（MVVM + DI）

- 组合根在 `App`（MEDI）：`App.Services` 注册全部服务与视图模型；业务依赖一律构造注入，
  页面代码隐藏只经 `App.Services` 取界面层基础件。
- 视图模型放 `StarCrew.Launcher/ViewModels`；用 CommunityToolkit.Mvvm：
  `[ObservableProperty]` 一律用 partial 属性写法，命令用 `[RelayCommand]`。
- 页面导航一律走 `INavigationService`（`NavigationTarget` 枚举），页面间不得互相 new；
  重复导航到当前目标由导航服务按帧去重。
- 用户提示一律经 `INotificationService` 发应用内通知，视图模型不直接接触 UI。
- XAML 绑定只用 `x:Bind`：页面在 `OnNavigatedTo` 里把导航参数赋给 `ViewModel` 属性，随后调用 `Bindings.Update()`。
- 对话框等离不开 UI 的交互留在代码隐藏；决策逻辑必须回视图模型（代码隐藏保持空壳）。
- 除日志外的全部文本文案均放在 resw 文件内；XAML 统一用 `{x:Bind i18n:Loc.Get('Key')}` 引用。

## 注释与文档

- 代码与资源文件**禁止任何注释**：`//`、`///`、`<!-- -->`、`.editorconfig` 的 `#` 一律不写。
  `check-comments.ps1` 机械拦截，加了注释直接失败；唯一例外是 VS 保存 `.resw` 时自动写入的
  ResX 头部，脚本按固定格式识别并跳过。
- 需要提前知道、又无法从签名看出来的东西（平台行为、null/失败/范围语义、外部依赖限制）
  一律写进 `PITFALLS.md`，改代码前先读；发现新坑补在那里，不要写回代码。
- 原因：AI 一次就能读完并理解实现，注释只额外消耗上下文；逻辑改了忘改注释会把后续 Agent 带偏。