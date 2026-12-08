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