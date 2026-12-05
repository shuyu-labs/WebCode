using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WebCodeCli.Domain.Common.Options;
using WebCodeCli.Domain.Domain.Service.Adapters;

namespace WebCodeCli.Domain.Tests;

public sealed class CliCatalogServiceTests
{
    [Fact]
    public void Definitions_LoadAllCatalogEntriesWithUniqueIds()
    {
        var service = CreateService(new CliCatalogOptions());

        Assert.Equal(61, service.Definitions.Count);
        Assert.Equal(
            service.Definitions.Count,
            service.Definitions.Select(d => d.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(service.Definitions, definition =>
        {
            Assert.False(string.IsNullOrWhiteSpace(definition.Id));
            Assert.False(string.IsNullOrWhiteSpace(definition.Name));
            Assert.NotNull(definition.Detect);
            Assert.NotEmpty(definition.Detect!.Executables);
        });
    }

    [Fact]
    public void TryGetDefinition_IsCaseInsensitiveAndParsesJsoncCapabilities()
    {
        var service = CreateService(new CliCatalogOptions());

        var claude = service.TryGetDefinition("CLAUDE");

        Assert.NotNull(claude);
        Assert.Equal("claude", claude!.Id);
        Assert.Equal("positional", claude.Capabilities?.Prompt?.Mode);
        Assert.NotNull(claude.Capabilities?.Permission?.Modes);
        Assert.Contains("full", claude.Capabilities!.Permission!.Modes!.Keys);
        Assert.NotNull(claude.Capabilities.Resume?.ById);
    }

    [Fact]
    public void HeadlessSpecs_ContainVerifiedEntriesForInstalledClis()
    {
        var service = CreateService(new CliCatalogOptions());

        foreach (var id in new[] { "copilot", "codebuddy", "pi" })
        {
            var spec = service.TryGetHeadlessSpec(id);
            Assert.NotNull(spec);
            Assert.True(spec!.Verified, $"{id} 应标记为已实测验证");
            Assert.False(string.IsNullOrWhiteSpace(spec.ArgumentTemplate));
            Assert.Contains("{prompt}", spec.ArgumentTemplate);
        }

        Assert.False(service.TryGetHeadlessSpec("gemini")!.Verified);
    }

    [Fact]
    public void GetCatalogToolConfigs_ReturnsOnlyVerifiedInstalledToolsByDefault()
    {
        var service = CreateService(new CliCatalogOptions(), _ => "/usr/bin/fake");

        var tools = service.GetCatalogToolConfigs(Array.Empty<string>());

        Assert.Equal(
            new[] { "codebuddy", "copilot", "pi" },
            tools.Select(t => t.Id).OrderBy(id => id, StringComparer.OrdinalIgnoreCase).ToArray());
        Assert.All(tools, tool =>
        {
            Assert.Equal("/usr/bin/fake", tool.Command);
            Assert.True(tool.Enabled);
            Assert.False(tool.UsePersistentProcess);
            Assert.Equal(600, tool.TimeoutSeconds);
            Assert.Contains("{prompt}", tool.ArgumentTemplate);
        });
    }

    [Fact]
    public void GetCatalogToolConfigs_ExcludesUnverifiedUnlessOptedIn()
    {
        var service = CreateService(new CliCatalogOptions { IncludeUnverified = true }, _ => "/usr/bin/fake");

        var ids = service.GetCatalogToolConfigs(Array.Empty<string>()).Select(t => t.Id).ToList();

        Assert.Contains("gemini", ids);
        Assert.Contains("aider", ids);
    }

    [Fact]
    public void GetCatalogToolConfigs_SkipsToolsWithoutHeadlessSpecAndRespectsExcludeIds()
    {
        var service = CreateService(new CliCatalogOptions(), _ => "/usr/bin/fake");

        var ids = service.GetCatalogToolConfigs(new[] { "copilot" }).Select(t => t.Id).ToList();

        Assert.DoesNotContain("copilot", ids);
        Assert.DoesNotContain("claude", ids);
        Assert.DoesNotContain("codex", ids);
        Assert.DoesNotContain("opencode", ids);
        Assert.DoesNotContain("aider", ids);
    }

    [Fact]
    public void GetCatalogToolConfigs_ReturnsEmptyWhenDisabled()
    {
        var service = CreateService(new CliCatalogOptions { Enabled = false }, _ => "/usr/bin/fake");

        Assert.Empty(service.GetCatalogToolConfigs(Array.Empty<string>()));
    }

    [Fact]
    public void GetCatalogToolConfigs_SkipsUninstalledToolsWhenOnlyInstalled()
    {
        var service = CreateService(new CliCatalogOptions(), _ => null);

        Assert.Empty(service.GetCatalogToolConfigs(Array.Empty<string>()));
    }

    [Fact]
    public void GetCatalogToolConfigs_KeepsUninstalledToolsWhenOnlyInstalledDisabled()
    {
        var service = CreateService(new CliCatalogOptions { OnlyInstalled = false }, _ => null);

        var tools = service.GetCatalogToolConfigs(Array.Empty<string>());

        Assert.NotEmpty(tools);
        Assert.All(tools, tool => Assert.False(string.IsNullOrWhiteSpace(tool.Command)));
    }

    private static CliCatalogService CreateService(
        CliCatalogOptions options,
        Func<CliCatalogDefinition, string?>? resolver = null)
    {
        return new CliCatalogService(
            Options.Create(options),
            NullLogger<CliCatalogService>.Instance,
            resolver ?? (_ => null));
    }
}
