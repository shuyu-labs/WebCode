# 更新日志

本文件记录 WebCode 的用户可见变更。版本与 `Directory.Build.props` 中的 `<Version>` 保持一致。

## 0.2.16 (2026-12-05)

### 新增
- **CLI 目录（声明式 CLI 支持）**：引入 Octopus 的 61 个 CLI 目录定义（MIT，含署名与许可文本）作为嵌入式资源，新增 `CliCatalogService`（加载、PATH 探测、生成工具配置）与 `GenericCliAdapter`（按 headless 规格组装参数）。
- `webcode-headless.json`：WebCode 维护的一次性（非交互）执行规格。已用本机 `--help` 实测验证并默认可用：`copilot`、`codebuddy`、`pi`；未实测的 `gemini`、`qwen`、`aider`、`goose`、`crush`、`amp` 默认不暴露。
- 新增 `CliCatalog` 配置节（`Enabled` / `OnlyInstalled` / `IncludeUnverified` / `DefaultTimeoutSeconds`）。
- 新增 23 个单元测试（目录加载、JSONC 解析、安装探测、参数组装、适配器优先级、DI 注册、执行器合并）。
- 文档：[docs/cli-catalog.md](./docs/cli-catalog.md)。

### 修复（测试宿主挂起）
- `PublishOutputConfigurationTests` 不再在单元测试里嵌套执行 `dotnet publish`（先 `WaitForExit` 再读重定向流会死锁，且会锁定被测项目输出、遗留构建进程，导致测试宿主崩溃并挂起整段 CI）。改为静态校验 `WebCodeCli.csproj` 的发布配置与 `appsettings.json` 内容。
- `FeishuChannelServiceTests` 的外部历史回填用例改为先等待替换卡片与回填内容落地（最长 15 秒），消除在较慢机器上的时序抖动。

### 修复（Linux 可移植性）
- 新增 `CrossPlatformPath`：展示用的“路径最后一段”同时识别 `/` 与 `\`，修复 Linux 上飞书卡片把 Windows 路径整串显示、以及工具调用摘要不缩短 PowerShell 路径的问题。
- 文件名清洗改为跨平台一致的非法字符集合（当前平台集合 ∪ Windows 集合），同一份提交 ID 在 Windows 与 Linux 生成相同的安全目录名。
- Superpowers 探测不再跳过隐藏条目：Linux 上 `.codex` / `.claude` / `.codex-plugin` 会被报告为 Hidden，默认枚举会跳过它们导致技能与插件探测不到。
- 平台相关测试改为按平台断言或仅在 Windows 运行：`GoalCapabilityServiceTests`（cmd/PowerShell 包装）、`RewriteCodexLaunchToNode`（.cmd 改写）、`ExternalCliSessionHistoryServiceTests`（路径分隔符）、`GitServiceTests`（大 stderr 用 shell 脚本替代 .cmd）。
- 23 个用 `cmd.exe` / `powershell.exe` 充当假 CLI 进程的 `CliExecutorServiceTests` 在非 Windows 平台跳过（后续可改为可移植假进程）。

### 修复
- 修复 3 个存量失败测试（此前未运行 CI 故未暴露）：`ReferencedMarkdownDocumentImporterTests` 使用不存在的硬编码路径、`ReplyDocumentOrchestratorTests` 断言依赖源码换行符（CRLF/LF）、`CliExecutorServiceTests` 临时目录清理在部分环境抛 `UnauthorizedAccessException`。
- CI 的格式检查改为步骤级 `continue-on-error`：仓库存在约 3900 处存量格式债务，清理前不应让 CI 变红。

### 说明
- Octopus 目录面向交互式 PTY，不含一次性执行参数（61 个定义中 38 个未声明 `prompt.mode`），因此没有 headless 规格的 CLI 不会出现在工具列表中。
- 通用适配器不做输出解析（原始文本流转），恢复会话使用“继续最近会话”语义。
- 配置中已定义的工具 Id 不会被目录覆盖；目录工具仍受用户工具权限策略约束，且不经过 `cc-switch`。
- 详见 [docs/cli-catalog.md](./docs/cli-catalog.md) 的已知限制。

## 0.2.15 (2026-12-05)

参考 Octopus 的可复用设计进行非破坏性升级，保持现有核心功能与数据兼容。

### 新增
- `GET /api/system/health`：匿名可访问的轻量健康检查（状态、版本、运行时长），可用于容器/反向代理探针。
- `GET /api/system/metrics`：需登录的系统指标接口（CPU/内存/进程摘要），可通过 `SystemMetrics:Enabled` 关闭。
- 系统状态页（`/system`）：展示健康状态、版本、运行时长、CPU、内存与资源使用进度条，支持手动刷新与 10 秒自动刷新；活动栏新增入口，带中/英/日/韩四种语言文案。
- `.github/workflows/ci.yml`：推送 main 与 PR 时自动还原、构建并运行两个测试项目；格式检查为建议性任务，不阻断构建。
- `CHANGELOG.md`：开始集中记录版本变更。

### 变更
- 引入 `Directory.Packages.props` 集中管理 NuGet 版本，csproj 不再内联版本号；两个测试项目用 `VersionOverride` 保留原有测试宿主/运行器版本。
- 新增 `.editorconfig` 统一代码风格（风格规则为建议级别，不新增编译告警）与 `global.json` 固定 .NET 10 SDK。
- `CommandScannerService` 扫描技能/命令目录时不再跟随符号链接与目录联接，并跳过不可访问目录；修复了某些用户环境下因 `~/.claude/skills` 中的链接导致应用启动崩溃的问题。
- `Directory.Build.props` 增加 `LangVersion=latest` 与中央包管理开关，版本升至 0.2.15。
- `appsettings.json` 新增可选的 `SystemMetrics` 节，默认 `{ Enabled: true, IncludeHostDetails: false }`。

### 兼容性与影响
- 不改动数据库、仓储、会话、飞书与 CLI 适配逻辑；无需数据迁移。
- 主机详细信息默认不暴露；如需展示，需显式设置 `SystemMetrics:IncludeHostDetails=true`。
- 活动栏新增一个图标，原有菜单行为不变。

## 0.2.14
- 飞书回复云文档相关修复，详见历史提交记录。
