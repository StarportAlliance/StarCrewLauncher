# 贡献指南

感谢您愿意花时间为本项目做出贡献！
StarportAlliance 使用 AI 主导的开发模式 (Vibe Coding) 持续维护 StarCrewLauncher，通常而言，大部分编码过程中需要注意的规则已被写入 [AGENTS.md](AGENTS.md) 中，如果您在贡献中人工编写代码，则您可能还需要阅读该文件，本文档恕不重复编码规则。

## 开发

### 初始化开发环境

要为 StarCrewLauncher 进行开发，您的环境需要安装以下组件：
- [PowerShell 7](https://github.com/PowerShell/powershell)
- [Git](https://git-scm.com/install/windows)
- [.NET 10](https://dotnet.microsoft.com/zh-cn/download/dotnet/10.0)
- [Windows 11 SDK (26100 版本)](https://learn.microsoft.com/zh-cn/windows/apps/windows-sdk/downloads)

为了方便开发调试，我们强烈建议您安装 [Visual Studio](https://visualstudio.microsoft.com/zh-cn/)（需要 2026 及更高版本），并在安装时勾选 `.NET 桌面开发` 与 `WinUI 应用程序开发`工作负载，这样通常情况下您应当自动勾选了安装 .NET 10；Windows 11 SDK 在工作负载中属于可选依赖，因而您需要在 WinUI 应用程序开发的可选依赖中勾选它（请选择 10.0.26100 开头的版本）。\
（我们真的强烈建议安装 VS，因为 StarCrewLauncher 不支持 Unpackaged 模式，直接 `dotnet build` 的 exe 无法运行。\
若您不通过 VS 打包运行，您需要每次改动后都使用 pack.bat 打包 MSIX 再安装才能预览改动，开发会极其麻烦。）

如果您不希望使用 .NET 10，您可以通过设置 `DOTNET_ROLL_FORWARD` 系统环境变量为 `Major` 或更改 [global.json](global.json) 中的 `rollForward` 为 `Major` 来强行使用更高版本的 .NET，更多信息请参阅 [Microsoft Learn](https://learn.microsoft.com/zh-cn/dotnet/core/versions/selection#values)。请注意，尽管 Microsoft 以惊人的兼容性屎山闻名，但这仍可能导致出现未知错误或怪异行为。

确保必要条件满足后，打开 PowerShell 7 执行以下命令：

```pwsh
git clone https://github.com/StarportAlliance/StarCrewLauncher.git

cd StarCrewLauncher

.\check.bat
```

若顺利完成，即代表您的开发环境已准备就绪。\
接下来，您可以通过 Visual Studio 打开项目解决方案后直接运行，若不使用 Visual Studio 也可根据下文生成自签证书打包后安装运行。

门禁默认不跑 NativeAOT 打包以保持速度；需要额外验证 NativeAOT 打包与 AOT 编译兼容性时，可传入 `--aot` 参数运行 `.\check.bat --aot`（不签名的验证包会输出到 `%TEMP%\scl-check-aot`），传入 `--skip-format` 则跳过格式化步骤。

### 签名 MSIX 包

MSIX 包需要签名，否则 App Installer 会阻止安装。但很遗憾，我们目前做不到使用受信任的签名证书签名 StarCrewLauncher，因而我们使用自签 + 手动信任方案：

首先 `cd` 到项目根目录，然后使用以下命令生成自签证书：

```powershell
$cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject "CN=Starport Alliance" -FriendlyName "StarCrewLauncher" -CertStoreLocation Cert:\CurrentUser\My -KeyExportPolicy Exportable -NotAfter (Get-Date).AddYears(5)
New-Item -ItemType Directory -Force .certs | Out-Null
Export-PfxCertificate -Cert $cert -FilePath .certs\StarCrewLauncher.pfx -Password ([System.Security.SecureString]::new())
Remove-Item "Cert:\CurrentUser\My\$($cert.Thumbprint)"
```

完成后，命令会在 `.certs` 目录下生成一个有效期为 5 年的无密码自签证书文件 `StarCrewLauncher.pfx`（若同名文件已存在会直接覆盖），打包脚本会自动使用该证书文件进行签名。\
5 年有效期用于减少手动更换证书及让用户重新信任证书的频率，如果您希望更长或更短，可调整上述命令中的 `.AddYears(5)` 为您需要的值。\
请注意，此证书未设密码保护。

自签名的 MSIX 仍需用户手动信任证书，否则 App Installer 仍会阻止安装。\
您可以选择在分发 MSIX 时指引用户手动信任证书：
```md
(右键 MSIX 包文件) -> 属性 -> 数字签名 -> (点击`嵌入式签名`中的签名数据) -> (点击下方的详细信息) -> 查看证书 -> 安装证书 -> (选择本地计算机) -> 下一步 -> (选择`将所有的证书都放入下列存储`) -> 浏览 -> (选择`受信任人`) -> 下一步 -> 完成
```
通过这些操作可以最小权限安装 StarCrewLauncher 所使用的签名证书。如果你觉得这些步骤过于复杂，你可以选择在分发 MSIX 时再额外附带一份 `.cer` 证书（应与 MSIX 包在同一目录下），并改为指引用户手动信任该证书。这么做虽仍不能完全跳过安装步骤，但可直接跳到上述安装流程的`安装证书`步骤，相对而言要更简便。

### 打包 MSIX

StarCrewLauncher 为了优化占用空间启用了 NativeAOT，因而若要进行打包您还需要额外安装 MSVC 生成工具，您可以在 Visual Studio Installer 中的单个组件类别中找到它，其被称为 `适用于 x64/x86 的 MSVC 生成工具(最新版)`。\
您也可以不依赖 VSI 安装它，例如通过 winget。有关更多信息，请参见 [Microsoft Learn](https://learn.microsoft.com/zh-cn/cpp/overview/acquire-msvc?view=msvc-180#install-msvc-by-using-winget)。

在您完成了上述工作后，您应该可以直接通过 pack.bat 打包 MSIX 包了。\
用法很简单：`.\pack.bat <版本号> [可选的自定义证书路径]`。\
如果一切正常，您应该可以在当前目录下的 `Releases\win-x64` 目录下找到打包好的 MSIX 包以及 App Installer 包。

> [!Note]
> 关于 App Installer 包 (`.appinstaller`)，它本质上是一个配置文件（甚至可以用记事本打开编辑），用于指示安装器去哪里下载 MSIX 包，并如何检查更新。\
> 更多信息请参阅 [Microsoft Learn](https://learn.microsoft.com/zh-cn/uwp/schemas/appinstallerschema/app-installer-file)。

## 规范

### Commit

Commit 规则只针对向主分支直接添加的代码。除非您被维护者告知会使用变基合并 (Rebase)，否则维护者通常会使用压缩合并 (Squash) 来合并您的代码，这种情况下维护者会重写您的 Commit 信息，因而您也就不需要操心这些了。
不过即便如此，也建议您遵守规则来保持可读性。

- Commit 信息需要遵循 [Conventional Commits](https://www.conventionalcommits.org/zh-hans/) 规范。语言始终使用简体中文。
  - 与标准有一点不同的是，Scope 始终省略，请不要添加 Scope。
  - 通常情况下，您不需要填写 Description，相对于在 Commit 里看 AI 生成的八股文，我们还是希望您在 Pull Request 中干练的总结您的变更。
- 您可以让您的 Agent 替您 Commit / Push 代码，但请注意您不能甩锅给 Agent，出了问题我们找的是你。

### Pull Request

- 打算新建 Pull Request 前，请先明确您的目标。如果它是功能新增、大规模的重构/优化，请先新建一个 issue 进行讨论，维护者无异议时再继续进行 PR。这可以很大程度的避免您的奇思妙想因与维护者意见不合而被埋没。问题修复、文档更改、杂项清理可直接发起 Pull Request。
- Pull Request 标题同样遵循 Conventional Commits 规范 (`fix:`、`feat:` 等)。
- 目前，仓库暂未推出 Pull Request Template，您只需总结好您的 Pull Request 有哪些变更即可。
- 不要在一个 PR 中同时提交多个不相关的功能或修改，每个 Pull Request 尽量只围绕一个可独立验收的目标。