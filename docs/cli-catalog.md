# CLI 目录（声明式 CLI 支持）

WebCode 0.2.16 起引入声明式 CLI 目录，用来在不写 C# 适配器的前提下接入更多 AI 编码 CLI。

## 组成

| 位置 | 内容 | 来源 |
| --- | --- | --- |
| `WebCodeCli.Domain/Domain/Service/Adapters/Catalog/<id>.json` | 61 个 CLI 的探测与能力定义 | 原样复制自 [Octopus](https://github.com/AIDotNet/Octopus)（MIT，见同目录 `LICENSE-Octopus.txt`） |
| `.../Catalog/webcode-headless.json` | WebCode 维护的**一次性（非交互）执行规格** | 本项目维护 |
| `CliCatalogService` | 加载嵌入式资源、探测本机安装、生成工具配置 | 本项目 |
| `GenericCliAdapter` | 按 headless 规格组装参数，不做结构化输出解析 | 本项目 |

## 为什么需要 headless 规格

Octopus 的目录面向**交互式 PTY 终端**：它在真终端里启动 CLI 并把提示词敲进去，因此目录里没有“一次性执行”参数（61 个定义中有 38 个连 `prompt.mode` 都没有声明）。

WebCode 采用一次性进程模型（启动进程 → 传入提示词 → 读取输出 → 退出），所以每个 CLI 还必须知道：

- 用哪个参数进入非交互模式（如 `-p`、`--print`、`run`）
- 用哪个参数放开权限（非交互下无法弹窗确认）
- 用哪个参数恢复会话
- 是否支持会话级模型覆盖

这些都写在 `webcode-headless.json` 里，`verified: true` 表示已用本机 `<cli> --help` 实测核对。

## 当前可直接使用的 CLI

已实测验证（本机 `--help` 核对）：

| Id | 非交互参数 | 权限 | 恢复 | 模型覆盖 |
| --- | --- | --- | --- | --- |
| `copilot` | `-p "{prompt}"` | `--allow-all` | `--continue` | `--model` |
| `codebuddy` | `-p --output-format text` | `-y` | `-c` | `--model` |
| `pi` | `-p --mode text` | 由工具自身策略决定 | `--continue` | `--model` |

未实测（默认不暴露，需显式开启）：`gemini`、`qwen`、`aider`、`goose`、`crush`、`amp`。
开启前请先执行对应 `--help` 核对参数。

其余 50 余个目录条目目前**只用于探测与展示**，因为还没有 headless 规格，不会出现在工具列表中。

## 配置

`appsettings.json`：

```json
"CliCatalog": {
  "Enabled": true,
  "OnlyInstalled": true,
  "IncludeUnverified": false,
  "DefaultTimeoutSeconds": 600
}
```

| 配置 | 默认 | 说明 |
| --- | --- | --- |
| `Enabled` | `true` | 是否把目录 CLI 合并进可用工具列表 |
| `OnlyInstalled` | `true` | 只暴露 PATH 中能解析到可执行文件的 CLI |
| `IncludeUnverified` | `false` | 是否暴露 `verified: false` 的规格 |
| `DefaultTimeoutSeconds` | `600` | 目录工具默认超时（秒），0 表示无限制 |

行为说明：

- 配置里已定义的工具 Id 不会被目录覆盖（`CliTools.Tools` 优先）。
- 目录工具同样受用户工具权限策略约束。
- 目录工具不经过 `cc-switch`（`cc-switch` 只管 Claude Code / Codex / OpenCode）。
- 通用适配器不做输出解析：输出按原始文本流转，没有结构化事件，也不会解析出会话 ID；恢复会话使用“继续最近会话”语义（`--continue` 一类），因此不依赖线程 ID。

## 新增或修正一个 CLI

1. 确认 `Catalog/<id>.json` 存在（来自上游 Octopus）。
2. 在本机执行 `<cli> --help`，确认非交互参数、权限参数、恢复参数、模型参数。
3. 在 `webcode-headless.json` 中新增条目，模板里的 `{prompt}` / `{model}` **必须用双引号包裹**（与现有适配器的转义约定一致）：

```json
{
  "id": "example",
  "verified": true,
  "notes": "实测 example --help：-p 非交互；--yes 跳过确认；--continue 恢复。",
  "argumentTemplate": "-p \"{prompt}\" --yes",
  "resumeArgumentTemplate": "-p \"{prompt}\" --yes --continue",
  "modelArgumentTemplate": "--model \"{model}\""
}
```

4. 重新构建（目录与规格是嵌入式资源）。

如果某个 CLI 不在 Octopus 目录里，也可以继续用现有的 `CliTools.Tools` 手工定义（`ArgumentTemplate` + `Command`），无需改代码。

## 已知限制

- 没有 PTY：目录 CLI 走管道重定向的一次性执行，不支持需要真终端的交互式 TUI。
- 无结构化输出：无法像 Claude Code / Codex 那样解析工具调用、待办、权限确认等事件。
- 恢复语义为“继续最近会话”，不支持按线程 ID 精确恢复。
- 未提供 headless 规格的 CLI 不会出现在工具列表。
