namespace WebCodeCli.Domain.Common.Options;

/// <summary>
/// CLI 目录（声明式 CLI 定义）配置。对应 appsettings.json 的 CliCatalog 节。
/// </summary>
public sealed class CliCatalogOptions
{
    /// <summary>是否把目录中的 CLI 合并进可用工具列表。</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>只暴露本机已安装（可在 PATH 中解析到可执行文件）的 CLI。</summary>
    public bool OnlyInstalled { get; set; } = true;

    /// <summary>是否暴露未实测验证（verified=false）的 headless 规格，默认关闭。</summary>
    public bool IncludeUnverified { get; set; }

    /// <summary>目录工具的默认超时时间（秒），0 表示无限制。</summary>
    public int DefaultTimeoutSeconds { get; set; } = 600;
}
