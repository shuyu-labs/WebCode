using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WebCodeCli.Domain.Common.Extensions;
using WebCodeCli.Domain.Common.Options;
using WebCodeCli.Domain.Domain.Model;

namespace WebCodeCli.Domain.Domain.Service.Adapters;

/// <summary>
/// 从嵌入式资源加载 CLI 目录定义与 headless 规格，并负责本机安装探测。
/// 目录定义来自 Octopus（MIT），headless 规格由 WebCode 维护。
/// </summary>
[ServiceDescription(typeof(ICliCatalogService), ServiceLifetime.Singleton)]
public sealed class CliCatalogService : ICliCatalogService
{
    /// <summary>已有专用适配器的工具，不走通用适配器。</summary>
    internal static readonly HashSet<string> BuiltInToolIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "claude",
        "claude-code",
        "codex",
        "opencode"
    };

    private const string HeadlessResourceSuffix = "webcode-headless.json";
    private static readonly TimeSpan DetectionCacheTtl = TimeSpan.FromSeconds(60);
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        // 目录定义是 JSONC：允许注释与尾随逗号。
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private readonly CliCatalogOptions _options;
    private readonly ILogger<CliCatalogService> _logger;
    private readonly Func<CliCatalogDefinition, string?> _executableResolver;
    private readonly List<CliCatalogDefinition> _definitions;
    private readonly Dictionary<string, CliHeadlessSpec> _headlessSpecs;
    private readonly ConcurrentDictionary<string, (string? Path, DateTime ExpiresAt)> _detectionCache =
        new(StringComparer.OrdinalIgnoreCase);

    public CliCatalogService(IOptions<CliCatalogOptions> options, ILogger<CliCatalogService> logger)
        : this(options, logger, null)
    {
    }

    /// <summary>测试用构造：可注入可执行文件解析函数。</summary>
    public CliCatalogService(
        IOptions<CliCatalogOptions> options,
        ILogger<CliCatalogService> logger,
        Func<CliCatalogDefinition, string?>? executableResolver)
    {
        _options = options.Value;
        _logger = logger;
        _executableResolver = executableResolver ?? DefaultResolveExecutable;
        _definitions = LoadDefinitions();
        _headlessSpecs = LoadHeadlessSpecs();
        _logger.LogInformation(
            "CLI 目录已加载：{DefinitionCount} 个定义，{HeadlessCount} 个 headless 规格",
            _definitions.Count,
            _headlessSpecs.Count);
    }

    public IReadOnlyList<CliCatalogDefinition> Definitions => _definitions;

    public CliCatalogDefinition? TryGetDefinition(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        return _definitions.FirstOrDefault(d => string.Equals(d.Id, id, StringComparison.OrdinalIgnoreCase));
    }

    public CliHeadlessSpec? TryGetHeadlessSpec(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        return _headlessSpecs.TryGetValue(id, out var spec) ? spec : null;
    }

    public string? ResolveExecutable(CliCatalogDefinition definition)
    {
        var executables = definition.Detect?.Executables;
        if (executables is not { Count: > 0 })
        {
            return null;
        }

        var cacheKey = string.Join("|", executables);
        if (_detectionCache.TryGetValue(cacheKey, out var cached) && cached.ExpiresAt > DateTime.UtcNow)
        {
            return cached.Path;
        }

        var resolved = _executableResolver(definition);
        _detectionCache[cacheKey] = (resolved, DateTime.UtcNow + DetectionCacheTtl);
        return resolved;
    }

    public List<CliToolConfig> GetCatalogToolConfigs(IEnumerable<string> excludeIds)
    {
        var result = new List<CliToolConfig>();
        if (!_options.Enabled)
        {
            return result;
        }

        var excluded = new HashSet<string>(excludeIds ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);

        foreach (var definition in _definitions)
        {
            if (string.IsNullOrWhiteSpace(definition.Id) || BuiltInToolIds.Contains(definition.Id))
            {
                continue;
            }

            if (excluded.Contains(definition.Id))
            {
                continue;
            }

            var spec = TryGetHeadlessSpec(definition.Id);
            if (spec == null || string.IsNullOrWhiteSpace(spec.ArgumentTemplate))
            {
                // 没有一次性执行规格的 CLI 无法在 WebCode 的进程模型下运行，不暴露。
                continue;
            }

            if (!spec.Verified && !_options.IncludeUnverified)
            {
                continue;
            }

            var executable = ResolveExecutable(definition);
            if (executable == null && _options.OnlyInstalled)
            {
                continue;
            }

            result.Add(new CliToolConfig
            {
                Id = definition.Id,
                Name = string.IsNullOrWhiteSpace(definition.Name) ? definition.Id : definition.Name,
                Description = BuildDescription(definition, spec),
                Command = executable ?? definition.Detect?.Executables.FirstOrDefault() ?? definition.Id,
                ArgumentTemplate = spec.ArgumentTemplate,
                LowInterruptionArgumentTemplate = spec.LowInterruptionArgumentTemplate ?? string.Empty,
                Enabled = true,
                TimeoutSeconds = _options.DefaultTimeoutSeconds,
                UsePersistentProcess = false
            });
        }

        return result;
    }

    public void InvalidateDetectionCache() => _detectionCache.Clear();

    private static string BuildDescription(CliCatalogDefinition definition, CliHeadlessSpec spec)
    {
        var parts = new List<string> { "CLI 目录" };
        if (!string.IsNullOrWhiteSpace(definition.Homepage))
        {
            parts.Add(definition.Homepage!);
        }

        if (!spec.Verified)
        {
            parts.Add("参数未实测验证");
        }

        return string.Join(" · ", parts);
    }

    private static List<CliCatalogDefinition> LoadDefinitions()
    {
        var definitions = new List<CliCatalogDefinition>();
        foreach (var resourceName in GetCatalogResourceNames())
        {
            if (resourceName.EndsWith(HeadlessResourceSuffix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            try
            {
                using var stream = OpenResource(resourceName);
                var definition = JsonSerializer.Deserialize<CliCatalogDefinition>(stream, SerializerOptions);
                if (definition != null && !string.IsNullOrWhiteSpace(definition.Id))
                {
                    definitions.Add(definition);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"加载 CLI 目录定义失败 {resourceName}: {ex.Message}");
            }
        }

        return definitions
            .OrderBy(d => d.Id, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static Dictionary<string, CliHeadlessSpec> LoadHeadlessSpecs()
    {
        var specs = new Dictionary<string, CliHeadlessSpec>(StringComparer.OrdinalIgnoreCase);
        var resourceName = GetCatalogResourceNames()
            .FirstOrDefault(name => name.EndsWith(HeadlessResourceSuffix, StringComparison.OrdinalIgnoreCase));
        if (resourceName == null)
        {
            return specs;
        }

        try
        {
            using var stream = OpenResource(resourceName);
            var document = JsonSerializer.Deserialize<CliHeadlessDocument>(stream, SerializerOptions);
            foreach (var spec in document?.Tools ?? new List<CliHeadlessSpec>())
            {
                if (!string.IsNullOrWhiteSpace(spec.Id))
                {
                    specs[spec.Id] = spec;
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"加载 headless 规格失败 {resourceName}: {ex.Message}");
        }

        return specs;
    }

    private static IEnumerable<string> GetCatalogResourceNames()
    {
        return typeof(CliCatalogService).Assembly
            .GetManifestResourceNames()
            .Where(name => name.Contains(".Catalog.", StringComparison.Ordinal) &&
                           name.EndsWith(".json", StringComparison.OrdinalIgnoreCase));
    }

    private static Stream OpenResource(string resourceName)
    {
        var stream = typeof(CliCatalogService).Assembly.GetManifestResourceStream(resourceName);
        return stream ?? throw new InvalidOperationException($"无法读取嵌入式资源 {resourceName}");
    }

    private static string? DefaultResolveExecutable(CliCatalogDefinition definition)
    {
        foreach (var executable in definition.Detect?.Executables ?? new List<string>())
        {
            if (string.IsNullOrWhiteSpace(executable))
            {
                continue;
            }

            if (Path.IsPathRooted(executable) && File.Exists(executable))
            {
                return executable;
            }

            var fromPath = SearchInPath(executable);
            if (fromPath != null)
            {
                return fromPath;
            }
        }

        return null;
    }

    private static string? SearchInPath(string name)
    {
        var pathValue = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(pathValue))
        {
            return null;
        }

        var extensions = new List<string> { string.Empty };
        if (OperatingSystem.IsWindows())
        {
            var pathExt = Environment.GetEnvironmentVariable("PATHEXT") ?? ".COM;.EXE;.BAT;.CMD;.PS1";
            extensions.AddRange(pathExt.Split(';', StringSplitOptions.RemoveEmptyEntries));
        }

        foreach (var directory in pathValue.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            foreach (var extension in extensions)
            {
                try
                {
                    var candidate = Path.Combine(directory.Trim(), name + extension);
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }
                }
                catch (Exception)
                {
                    // 忽略无效 PATH 片段。
                }
            }
        }

        return null;
    }
}
