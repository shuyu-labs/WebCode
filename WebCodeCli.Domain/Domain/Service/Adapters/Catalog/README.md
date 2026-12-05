# CLI 目录定义

本目录的 `<id>.json` 来自 [Octopus](https://github.com/AIDotNet/Octopus) 的 `src/Octopus.Agents/Catalog`，
采用 MIT 许可（见 `LICENSE-Octopus.txt`），原样复制以便与上游保持可同步。

- 这些定义描述的是**交互式终端模式**所需的元数据：可执行文件探测、版本参数、安装提示、
  模型/权限/恢复/附加目录等能力声明。
- Octopus 的目录**不包含一次性（非交互）执行参数**，而 WebCode 采用一次性进程模型，
  因此真正可运行的工具还需要 `webcode-headless.json` 中的 headless 规格。
- `webcode-headless.json` 由 WebCode 维护，`verified: true` 表示已用本机 `<cli> --help` 实测核对；
  `verified: false` 的条目默认不暴露，需显式开启 `CliCatalog:IncludeUnverified`。

不要直接修改 `<id>.json`：上游更新时会被覆盖；请在 `webcode-headless.json` 里补充。
