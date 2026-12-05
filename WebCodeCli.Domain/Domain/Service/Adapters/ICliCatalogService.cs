using WebCodeCli.Domain.Domain.Model;

namespace WebCodeCli.Domain.Domain.Service.Adapters;

/// <summary>
/// 声明式 CLI 目录服务：加载目录定义与 WebCode 的 headless 规格，并探测本机安装情况。
/// </summary>
public interface ICliCatalogService
{
    /// <summary>全部目录定义（按 Id 排序）。</summary>
    IReadOnlyList<CliCatalogDefinition> Definitions { get; }

    CliCatalogDefinition? TryGetDefinition(string id);

    CliHeadlessSpec? TryGetHeadlessSpec(string id);

    /// <summary>解析该定义在本机的可执行文件路径；未安装返回 null。</summary>
    string? ResolveExecutable(CliCatalogDefinition definition);

    /// <summary>
    /// 生成可合并进可用工具列表的配置。
    /// </summary>
    /// <param name="excludeIds">已在配置中定义的工具 Id，避免重复。</param>
    List<CliToolConfig> GetCatalogToolConfigs(IEnumerable<string> excludeIds);

    void InvalidateDetectionCache();
}
