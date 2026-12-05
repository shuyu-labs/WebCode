namespace WebCodeCli.Domain.Domain.Service.Adapters;

/// <summary>
/// 单个 CLI 的目录定义（来自 Octopus 目录，字段按需裁剪）。
/// </summary>
public sealed class CliCatalogDefinition
{
    public int Schema { get; set; }
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public string? Homepage { get; set; }
    public bool Verified { get; set; }
    public CliCatalogDetect? Detect { get; set; }
    public CliCatalogCapabilities? Capabilities { get; set; }
}

public sealed class CliCatalogDetect
{
    public List<string> Executables { get; set; } = new();
    public List<string>? VersionArgs { get; set; }
    public string? VersionRegex { get; set; }
    public List<CliCatalogInstallHint>? InstallHints { get; set; }
}

public sealed class CliCatalogInstallHint
{
    public string Kind { get; set; } = string.Empty;
    public string Command { get; set; } = string.Empty;
}

public sealed class CliCatalogCapabilities
{
    public CliCatalogPrompt? Prompt { get; set; }
    public CliCatalogResume? Resume { get; set; }
    public CliCatalogPermission? Permission { get; set; }
    public CliCatalogModel? Model { get; set; }
    public CliCatalogAdditionalDirs? AdditionalDirs { get; set; }
    public bool ExtraArgs { get; set; }
}

public sealed class CliCatalogPrompt
{
    public string? Mode { get; set; }
    public List<string>? Args { get; set; }
}

public sealed class CliCatalogResume
{
    public List<string>? ContinueLatest { get; set; }
    public List<string>? ById { get; set; }
}

public sealed class CliCatalogPermission
{
    public string? Default { get; set; }
    public Dictionary<string, CliCatalogPermissionMode>? Modes { get; set; }
}

public sealed class CliCatalogPermissionMode
{
    public List<string> Args { get; set; } = new();
    public bool Danger { get; set; }
}

public sealed class CliCatalogModel
{
    public List<string>? Args { get; set; }
    public bool AllowCustom { get; set; }
    public List<CliCatalogModelOption>? Options { get; set; }
}

public sealed class CliCatalogModelOption
{
    public string? Id { get; set; }
    public string? Label { get; set; }
    public string? Note { get; set; }
}

public sealed class CliCatalogAdditionalDirs
{
    public string? Mode { get; set; }
    public List<string>? Args { get; set; }
}

/// <summary>
/// WebCode 维护的一次性（非交互）执行规格。
/// Octopus 目录面向交互式 PTY，不含这些参数，因此单独维护。
/// </summary>
public sealed class CliHeadlessSpec
{
    public string Id { get; set; } = string.Empty;

    /// <summary>是否已用本机 <c>&lt;cli&gt; --help</c> 实测核对。</summary>
    public bool Verified { get; set; }

    public string? Notes { get; set; }

    /// <summary>新会话参数模板，支持 {prompt} 与 {cliThreadId}。</summary>
    public string ArgumentTemplate { get; set; } = string.Empty;

    /// <summary>恢复会话参数模板；为空表示不支持恢复。</summary>
    public string? ResumeArgumentTemplate { get; set; }

    /// <summary>少打断继续参数模板；为空表示不支持。</summary>
    public string? LowInterruptionArgumentTemplate { get; set; }

    /// <summary>模型覆盖参数模板，支持 {model}；为空表示不支持会话级模型覆盖。</summary>
    public string? ModelArgumentTemplate { get; set; }
}

/// <summary>webcode-headless.json 的根结构。</summary>
public sealed class CliHeadlessDocument
{
    public int Schema { get; set; }
    public List<CliHeadlessSpec> Tools { get; set; } = new();
}
