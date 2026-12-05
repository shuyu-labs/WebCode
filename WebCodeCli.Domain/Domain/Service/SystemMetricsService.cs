using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WebCodeCli.Domain.Common.Extensions;
using WebCodeCli.Domain.Common.Options;

namespace WebCodeCli.Domain.Domain.Service;

/// <summary>
/// 系统指标服务。设计参考 Octopus.Core.SystemMetrics 的“归一化快照”，
/// 但只采集 WebCode 运行所需且非敏感的字段，且全部为同步纯读取，便于单测。
/// </summary>
[ServiceDescription(typeof(ISystemMetricsService), ServiceLifetime.Singleton)]
public sealed class SystemMetricsService : ISystemMetricsService
{
    private readonly SystemMetricsOptions _options;
    private readonly long _startedAtMs = Environment.TickCount64;
    private readonly string _version = ResolveVersion();

    public SystemMetricsService(IOptions<SystemMetricsOptions> options)
    {
        _options = options.Value;
    }

    public SystemHealthSnapshot GetHealth()
    {
        return new SystemHealthSnapshot
        {
            Status = "ok",
            Version = _version,
            UptimeSeconds = SystemMetricsFormatters.ComputeUptimeSeconds(_startedAtMs, Environment.TickCount64),
            SampledAt = DateTimeOffset.UtcNow
        };
    }

    public SystemMetricsSnapshot GetSnapshot()
    {
        var stopwatch = Stopwatch.StartNew();
        var gcInfo = GC.GetGCMemoryInfo();
        using var process = Process.GetCurrentProcess();

        var totalBytes = Math.Max(0, gcInfo.TotalAvailableMemoryBytes);
        var usedBytes = Math.Max(0, Math.Min(totalBytes, gcInfo.MemoryLoadBytes));
        var usedPercent = totalBytes > 0
            ? SystemMetricsFormatters.ClampPercent((double)usedBytes / totalBytes * 100)
            : 0;

        var host = new SystemHostInfo
        {
            Os = SystemMetricsFormatters.ResolveOsId()
        };
        if (_options.IncludeHostDetails)
        {
            host.OsVersion = Environment.OSVersion.VersionString;
            host.Architecture = RuntimeInformation.ProcessArchitecture.ToString();
            host.Hostname = Environment.MachineName;
        }

        var snapshot = new SystemMetricsSnapshot
        {
            Health = GetHealth(),
            Host = host,
            Cpu = new CpuMetrics
            {
                LogicalProcessorCount = Environment.ProcessorCount,
                ProcessCpuSeconds = Math.Max(0, process.TotalProcessorTime.TotalSeconds),
                ProcessThreads = Math.Max(0, process.Threads.Count)
            },
            Memory = new MemoryMetrics
            {
                TotalBytes = totalBytes,
                UsedBytes = usedBytes,
                UsedPercent = usedPercent,
                ProcessWorkingSetBytes = Math.Max(0, process.WorkingSet64),
                ProcessPrivateBytes = Math.Max(0, process.PrivateMemorySize64),
                GcHeapBytes = Math.Max(0, GC.GetTotalMemory(false))
            },
            SampledAtMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };

        stopwatch.Stop();
        snapshot.DurationMs = stopwatch.ElapsedMilliseconds;
        return snapshot;
    }

    private static string ResolveVersion()
    {
        var assembly = Assembly.GetEntryAssembly() ?? typeof(SystemMetricsService).Assembly;
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(informational))
        {
            return informational.Split('+')[0];
        }

        return assembly.GetName().Version?.ToString() ?? "unknown";
    }
}
