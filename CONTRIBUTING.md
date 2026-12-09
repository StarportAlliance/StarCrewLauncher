# 贡献指南

感谢您愿意花时间为本项目做出贡献！
StarportAlliance 使用 AI 主导的开发模式 (Vibe Coding) 持续维护 StarCrewLauncher，通常而言，大部分编码过程中需要注意的规则已被写入 [AGENTS.md](AGENTS.md) 中，如果您在贡献中人工编写代码，则您可能还需要阅读该文件，本文档恕不重复编码规则。

## Commit

Commit 规则只针对向主分支直接添加的代码。除非您被维护者告知会使用变基合并 (Rebase)，否则维护者通常会使用压缩合并 (Squash) 来合并您的代码，这种情况下维护者会重写您的 Commit 信息，因而您也就不需要操心这些了。
不过即便如此，也建议您遵守规则来保持可读性。

- Commit 信息需要遵循 [Conventional Commits](https://www.conventionalcommits.org/zh-hans/) 规范。语言始终使用简体中文。
  - 与标准有一点不同的是，Scope 始终省略，请不要添加 Scope。
  - 通常情况下，您不需要填写 Description，相对于在 Commit 里看 AI 生成的八股文，我们还是希望您在 Pull Request 中干练的总结您的变更。
- 您可以让您的 Agent 替您 Commit / Push 代码，但请注意您不能甩锅给 Agent，出了事我们找你负责。

## Pull Request

- 打算新建 Pull Request 前，请先明确您的目标。如果它是功能新增、大规模的重构/优化，请先新建一个 issue 进行讨论，维护者无异议时再继续进行 PR。这可以很大程度的避免您的奇思妙想因与维护者意见不合而被埋没。问题修复、文档更改、杂项清理可直接发起 Pull Request。
- Pull Request 标题同样遵循 Conventional Commits 规范 (`fix:`、`feat:` 等)。
- 目前，仓库暂未推出 Pull Request Template，您只需总结好您的 Pull Request 有哪些变更即可。
- 不要在一个 PR 中同时提交多个不相关的功能或修改，每个 Pull Request 尽量只围绕一个可独立验收的目标。

## 签名 MSIX 包

MSIX 包需要签名，否则 App Installer 会阻止安装。但很遗憾，我们目前做不到使用受信任的签名证书签名 StarCrewLauncher，因而我们使用自签 + 手动信任方案：

首先 `cd` 到项目根目录，然后使用以下命令生成自签证书：

```powershell
$cert = New-SelfSignedCertificate -Type CodeSigningCert -Subject "CN=Starport Alliance" -FriendlyName "StarCrewLauncher" -CertStoreLocation Cert:\CurrentUser\My -KeyExportPolicy Exportable -NotAfter (Get-Date).AddYears(3)
New-Item -ItemType Directory -Force .certs | Out-Null
Export-PfxCertificate -Cert $cert -FilePath .certs\StarCrewLauncher.pfx -Password (Read-Host -AsSecureString "PFX 密码")
Remove-Item "Cert:\CurrentUser\My\$($cert.Thumbprint)"
```

该命令将会要求你输入 PFX 密码，用于加密导出的证书文件，这是您自行输入的，通常使用随机生成的至少 10 位密码以保证安全性。请保管好此密码，在打包时脚本会要求您输入以解密证书文件。\
完成后，脚本会在 `.certs` 目录下生成一个有效期为 3 年的自签证书文件 `StarCrewLauncher.pfx`，打包脚本会自动使用 `.certs` 目录下的该证书文件进行签名。\
3 年有效期是为了保障安全性同时降低了用户手动更新证书的频率的平衡之选，如果您希望更长或更短调整上述命令中 `.AddYears(3)` 为您需要的值即可。

自签名的 MSIX 仍需用户手动信任证书，否则 App Installer 仍会阻止安装。\
您可以选择在分发 MSIX 时指引用户手动信任证书：
```md
(右键 MSIX 包文件) -> 属性 -> 数字签名 -> (点击`嵌入式签名`中的签名数据) -> (点击下方的详细信息) -> 查看证书 -> 安装证书 -> (选择本地计算机) -> 下一步 -> (选择`将所有的证书都放入下列存储`) -> 浏览 -> (选择`受信任人`) -> 下一步 -> 完成
```
通过这些操作可以最小权限安装 StarCrewLauncher 所使用的签名证书。如果你觉得这些步骤过于复杂，你可以选择在分发 MSIX 时再额外附带一份 `.cer` 证书（应与 MSIX 包在同一目录下），并改为指引用户手动信任该证书。这么做虽仍不能完全跳过安装步骤，但可直接跳到上述安装流程的`安装证书`步骤，相对而言要更简便。