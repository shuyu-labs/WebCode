using Microsoft.Extensions.DependencyInjection;
using WebCodeCli.Domain.Common.Extensions;
using WebCodeCli.Domain.Domain.Model;

namespace WebCodeCli.Domain.Domain.Service.Adapters;

/// <summary>
/// 目录 CLI 的通用适配器：参数完全由 <c>webcode-headless.json</c> 的 headless 规格驱动，
/// 不做结构化输出解析（原始输出按文本流转），因此 <see cref="SupportsStreamParsing"/> 为 false。
/// 专用适配器（Claude Code / Codex / OpenCode）优先级更高，不会被本适配器接管。
/// </summary>
[ServiceDescription(typeof(ICliToolAdapter), ServiceLifetime.Singleton)]
public sealed class GenericCliAdapter : ICliToolAdapter
{
    private readonly ICliCatalogService _catalog;

    public GenericCliAdapter(ICliCatalogService catalog)
    {
        _catalog = catalog;
    }

    public string[] SupportedToolIds => _catalog.Definitions
        .Select(definition => definition.Id)
        .Where(id => !CliCatalogService.BuiltInToolIds.Contains(id) && _catalog.TryGetHeadlessSpec(id) != null)
        .ToArray();

    public bool SupportsStreamParsing => false;

    public bool CanHandle(CliToolConfig tool)
    {
        if (tool == null || string.IsNullOrWhiteSpace(tool.Id))
        {
            return false;
        }

        if (CliCatalogService.BuiltInToolIds.Contains(tool.Id))
        {
            return false;
        }

        return _catalog.TryGetHeadlessSpec(tool.Id) != null;
    }

    public string BuildArguments(CliToolConfig tool, string prompt, CliSessionContext context)
    {
        var spec = RequireSpec(tool);
        var template = ResolveTemplate(tool, spec, context);
        var arguments = ApplyPlaceholders(template, prompt, context);
        return AppendModelOverride(arguments, spec, context);
    }

    public string BuildLowInterruptionArguments(CliToolConfig tool, CliSessionContext context)
    {
        var spec = RequireSpec(tool);
        var template = !string.IsNullOrWhiteSpace(tool.LowInterruptionArgumentTemplate)
            ? tool.LowInterruptionArgumentTemplate
            : spec.LowInterruptionArgumentTemplate;

        if (string.IsNullOrWhiteSpace(template))
        {
            throw new InvalidOperationException($"工具 '{tool.Id}' 未提供少打断继续参数模板，不支持该操作。");
        }

        return ApplyPlaceholders(template, string.Empty, context);
    }

    public CliOutputEvent? ParseOutputLine(string line) => null;

    public string? ExtractSessionId(CliOutputEvent outputEvent) => null;

    public string? ExtractAssistantMessage(CliOutputEvent outputEvent) => null;

    public string GetEventTitle(CliOutputEvent outputEvent) => outputEvent?.Title ?? string.Empty;

    public string GetEventBadgeClass(CliOutputEvent outputEvent) => string.Empty;

    public string GetEventBadgeLabel(CliOutputEvent outputEvent) => string.Empty;

    private CliHeadlessSpec RequireSpec(CliToolConfig tool)
    {
        if (tool == null || string.IsNullOrWhiteSpace(tool.Id))
        {
            throw new InvalidOperationException("工具配置缺少 Id。");
        }

        return _catalog.TryGetHeadlessSpec(tool.Id)
               ?? throw new InvalidOperationException($"工具 '{tool.Id}' 没有可用的 headless 规格。");
    }

    private static string ResolveTemplate(CliToolConfig tool, CliHeadlessSpec spec, CliSessionContext context)
    {
        // 用户在 CliTools.Tools 中显式配置的模板优先。
        if (!string.IsNullOrWhiteSpace(tool.ArgumentTemplate))
        {
            return tool.ArgumentTemplate;
        }

        if (context.IsResume)
        {
            if (string.IsNullOrWhiteSpace(spec.ResumeArgumentTemplate))
            {
                throw new InvalidOperationException($"工具 '{tool.Id}' 不支持会话恢复（未提供 ResumeArgumentTemplate）。");
            }

            return spec.ResumeArgumentTemplate!;
        }

        if (string.IsNullOrWhiteSpace(spec.ArgumentTemplate))
        {
            throw new InvalidOperationException($"工具 '{tool.Id}' 缺少 ArgumentTemplate。");
        }

        return spec.ArgumentTemplate;
    }

    private static string ApplyPlaceholders(string template, string prompt, CliSessionContext context)
    {
        return template
            .Replace("{prompt}", EscapeShellArgument(prompt))
            .Replace("{cliThreadId}", context?.CliThreadId ?? string.Empty);
    }

    private static string AppendModelOverride(string arguments, CliHeadlessSpec spec, CliSessionContext context)
    {
        var model = context?.LaunchModelOverride;
        if (string.IsNullOrWhiteSpace(model) || string.IsNullOrWhiteSpace(spec.ModelArgumentTemplate))
        {
            return arguments;
        }

        return $"{arguments} {spec.ModelArgumentTemplate!.Replace("{model}", EscapeShellArgument(model!))}".Trim();
    }

    /// <summary>与现有适配器保持一致的参数转义约定：模板中用双引号包裹占位符。</summary>
    private static string EscapeShellArgument(string input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return input;
        }

        return input
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("\n", "\\n")
            .Replace("\r", "\\r")
            .Replace("\t", "\\t");
    }
}
