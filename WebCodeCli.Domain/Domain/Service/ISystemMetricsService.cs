namespace WebCodeCli.Domain.Domain.Service;

/// <summary>
/// 提供应用自身的健康检查与系统指标快照。
/// </summary>
public interface ISystemMetricsService
{
    SystemHealthSnapshot GetHealth();
    SystemMetricsSnapshot GetSnapshot();
}
