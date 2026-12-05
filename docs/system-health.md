# 系统健康与指标

WebCode 0.2.15 起提供轻量健康检查与系统指标接口，设计参考 Octopus 的归一化系统指标快照，但只保留 Web 部署监控需要的非敏感字段。

## 接口

### `GET /api/system/health`

匿名可访问，适合容器、反向代理或监控探针。只返回：

```json
{
  "status": "ok",
  "version": "0.2.15",
  "uptimeSeconds": 1234,
  "sampledAt": "2026-12-05T03:00:00+00:00"
}
```

### `GET /api/system/metrics`

需要登录。返回健康信息、主机信息、CPU 与内存快照：

```json
{
  "health": { "status": "ok", "version": "0.2.15", "uptimeSeconds": 1234, "sampledAt": "..." },
  "host": { "os": "linux", "osVersion": null, "architecture": null, "hostname": null },
  "cpu": { "logicalProcessorCount": 8, "processCpuSeconds": 12.34, "processThreads": 42 },
  "memory": {
    "totalBytes": 17179869184,
    "usedBytes": 8589934592,
    "usedPercent": 50,
    "processWorkingSetBytes": 268435456,
    "processPrivateBytes": 301989888,
    "gcHeapBytes": 67108864
  },
  "sampledAtMs": 1764908400000,
  "durationMs": 2
}
```

## 配置

`appsettings.json`：

```json
"SystemMetrics": {
  "Enabled": true,
  "IncludeHostDetails": false
}
```

| 配置 | 默认 | 说明 |
| --- | --- | --- |
| `Enabled` | `true` | 关闭后 `/api/system/metrics` 返回 404；健康检查仍可用。 |
| `IncludeHostDetails` | `false` | 开启后才返回 OS 版本、进程架构与主机名。默认不暴露部署信息。 |

## 界面

登录后点击活动栏中的“系统状态”图标，或直接访问 `/system`。页面支持手动刷新与 10 秒自动刷新；自动刷新在离开页面时随组件销毁而停止。

## 实现位置

- `WebCodeCli.Domain/Common/Options/SystemMetricsOptions.cs`
- `WebCodeCli.Domain/Domain/Service/SystemMetricsModels.cs`（含可单测的纯函数 `SystemMetricsFormatters`）
- `WebCodeCli.Domain/Domain/Service/SystemMetricsService.cs`
- `WebCodeCli/Controllers/SystemController.cs`
- `WebCodeCli/Pages/SystemStatus.razor` + `.razor.cs`
