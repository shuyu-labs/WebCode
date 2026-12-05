namespace WebCodeCli.Domain.Common.Options;

/// <summary>
/// 系统状态与指标接口配置。对应 appsettings.json 的 SystemMetrics 节。
/// </summary>
public sealed class SystemMetricsOptions
{
    /// <summary>是否启用 /api/system/metrics。关闭后接口返回 404。</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>是否暴露主机名、系统版本等主机细节（默认关闭，避免泄露部署信息）。</summary>
    public bool IncludeHostDetails { get; set; }
}
