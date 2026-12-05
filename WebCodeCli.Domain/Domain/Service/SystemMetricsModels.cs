namespace WebCodeCli.Domain.Domain.Service;

/// <summary>
/// 轻量健康检查载荷：只暴露状态、版本、运行时长，可用于容器探针。
/// </summary>
public sealed class SystemHealthSnapshot
{
    public string Status { get; set; } = "ok";
    public string Version { get; set; } = "";
    public long UptimeSeconds { get; set; }
    public DateTimeOffset SampledAt { get; set; }
}

/// <summary>
/// 主机信息。敏感字段由 SystemMetricsOptions.IncludeHostDetails 控制。
/// </summary>
public sealed class SystemHostInfo
{
    /// <summary>windows / linux / macos / unknown。</summary>
    public string Os { get; set; } = "unknown";
    public string? OsVersion { get; set; }
    public string? Architecture { get; set; }
    public string? Hostname { get; set; }
}

/// <summary>CPU 与进程指标（只取应用进程，不暴露命令行）。</summary>
public sealed class CpuMetrics
{
    public int LogicalProcessorCount { get; set; }
    public double ProcessCpuSeconds { get; set; }
    public int ProcessThreads { get; set; }
}

/// <summary>内存指标（系统 + 应用进程）。</summary>
public sealed class MemoryMetrics
{
    public long TotalBytes { get; set; }
    public long UsedBytes { get; set; }
    public double UsedPercent { get; set; }
    public long ProcessWorkingSetBytes { get; set; }
    public long ProcessPrivateBytes { get; set; }
    public long GcHeapBytes { get; set; }
}

/// <summary>
/// 归一化的系统指标快照，设计参考 Octopus.Core.SystemMetrics，
/// 但只保留 Web 部署监控需要的非敏感字段。
/// </summary>
public sealed class SystemMetricsSnapshot
{
    public SystemHealthSnapshot Health { get; set; } = new();
    public SystemHostInfo Host { get; set; } = new();
    public CpuMetrics Cpu { get; set; } = new();
    public MemoryMetrics Memory { get; set; } = new();
    public long SampledAtMs { get; set; }
    public long DurationMs { get; set; }
}

/// <summary>可独立单测的纯函数集合。</summary>
public static class SystemMetricsFormatters
{
    public static double ClampPercent(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return 0;
        }

        return Math.Min(100, Math.Max(0, value));
    }

    public static long ComputeUptimeSeconds(long startedAtMs, long nowMs)
    {
        return Math.Max(0, (nowMs - startedAtMs) / 1000);
    }

    public static string ResolveOsId()
    {
        if (OperatingSystem.IsWindows())
        {
            return "windows";
        }

        if (OperatingSystem.IsMacOS())
        {
            return "macos";
        }

        return OperatingSystem.IsLinux() ? "linux" : "unknown";
    }

    public static string FormatBytes(long bytes)
    {
        if (bytes <= 0)
        {
            return "0 B";
        }

        string[] units = { "B", "KiB", "MiB", "GiB", "TiB" };
        double value = bytes;
        var index = 0;
        while (value >= 1024 && index < units.Length - 1)
        {
            value /= 1024;
            index++;
        }

        return index == 0 ? $"{bytes} B" : $"{value:0.#} {units[index]}";
    }

    public static string FormatUptime(long seconds)
    {
        if (seconds <= 0)
        {
            return "0m";
        }

        var days = seconds / 86400;
        var hours = seconds % 86400 / 3600;
        var minutes = seconds % 3600 / 60;

        return days > 0
            ? $"{days}d {hours:00}h {minutes:00}m"
            : $"{hours}h {minutes:00}m";
    }
}
