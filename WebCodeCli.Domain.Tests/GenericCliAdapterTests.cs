using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WebCodeCli.Domain.Common.Extensions;
using WebCodeCli.Domain.Common.Options;
using WebCodeCli.Domain.Domain.Model;
using WebCodeCli.Domain.Domain.Service.Adapters;

namespace WebCodeCli.Domain.Tests;

public sealed class GenericCliAdapterTests
{
    [Fact]
    public void CanHandle_ClaimsCatalogToolsButNotBuiltInAdapters()
    {
        var adapter = CreateAdapter();

        Assert.True(adapter.CanHandle(new CliToolConfig { Id = "copilot" }));
        Assert.True(adapter.CanHandle(new CliToolConfig { Id = "PI" }));
        Assert.False(adapter.CanHandle(new CliToolConfig { Id = "claude-code" }));
        Assert.False(adapter.CanHandle(new CliToolConfig { Id = "codex" }));
        Assert.False(adapter.CanHandle(new CliToolConfig { Id = "opencode" }));
        Assert.False(adapter.CanHandle(new CliToolConfig { Id = "not-a-cli" }));
        Assert.False(adapter.CanHandle(null!));
    }

    [Fact]
    public void SupportedToolIds_ExcludeBuiltInTools()
    {
        var adapter = CreateAdapter();

        Assert.Contains("copilot", adapter.SupportedToolIds);
        Assert.DoesNotContain("claude", adapter.SupportedToolIds);
        Assert.DoesNotContain("codex", adapter.SupportedToolIds);
        Assert.DoesNotContain("opencode", adapter.SupportedToolIds);
    }

    [Fact]
    public void SupportsStreamParsing_IsFalseAndParsingReturnsNull()
    {
        var adapter = CreateAdapter();

        Assert.False(adapter.SupportsStreamParsing);
        Assert.Null(adapter.ParseOutputLine("{\"type\":\"anything\"}"));
        Assert.Null(adapter.ExtractSessionId(new CliOutputEvent()));
        Assert.Null(adapter.ExtractAssistantMessage(new CliOutputEvent()));
    }

    [Fact]
    public void BuildArguments_UsesFreshTemplateAndEscapesPrompt()
    {
        var adapter = CreateAdapter();
        var tool = new CliToolConfig { Id = "codebuddy" };

        var arguments = adapter.BuildArguments(tool, "say \"hi\"", new CliSessionContext());

        Assert.Equal("-p --output-format text -y \"say \\\"hi\\\"\"", arguments);
    }

    [Fact]
    public void BuildArguments_UsesResumeTemplateWhenResuming()
    {
        var adapter = CreateAdapter();
        var tool = new CliToolConfig { Id = "pi" };

        var arguments = adapter.BuildArguments(
            tool,
            "continue please",
            new CliSessionContext { CliThreadId = "thread-1" });

        Assert.Equal("-p --mode text --continue \"continue please\"", arguments);
    }

    [Fact]
    public void BuildArguments_AppendsModelOverrideWhenSupported()
    {
        var adapter = CreateAdapter();
        var tool = new CliToolConfig { Id = "copilot" };

        var arguments = adapter.BuildArguments(
            tool,
            "hello",
            new CliSessionContext { LaunchModelOverride = "gpt-5" });

        Assert.Equal("-p \"hello\" --allow-all --no-color --model \"gpt-5\"", arguments);
    }

    [Fact]
    public void BuildArguments_PrefersConfiguredTemplate()
    {
        var adapter = CreateAdapter();
        var tool = new CliToolConfig { Id = "copilot", ArgumentTemplate = "--custom \"{prompt}\"" };

        var arguments = adapter.BuildArguments(tool, "hi", new CliSessionContext());

        Assert.Equal("--custom \"hi\"", arguments);
    }

    [Fact]
    public void BuildArguments_ThrowsWhenResumeNotSupported()
    {
        var adapter = CreateAdapter();
        var tool = new CliToolConfig { Id = "aider" };

        Assert.Throws<InvalidOperationException>(() =>
            adapter.BuildArguments(tool, "hi", new CliSessionContext { CliThreadId = "thread-1" }));
    }

    [Fact]
    public void BuildArguments_ThrowsForUnknownTool()
    {
        var adapter = CreateAdapter();

        Assert.Throws<InvalidOperationException>(() =>
            adapter.BuildArguments(new CliToolConfig { Id = "not-a-cli" }, "hi", new CliSessionContext()));
    }

    [Fact]
    public void BuildLowInterruptionArguments_ThrowsWhenTemplateMissing()
    {
        var adapter = CreateAdapter();

        Assert.Throws<InvalidOperationException>(() =>
            adapter.BuildLowInterruptionArguments(
                new CliToolConfig { Id = "copilot" },
                new CliSessionContext { CliThreadId = "thread-1" }));
    }

    [Fact]
    public void Factory_PrefersBuiltInAdaptersOverGenericAdapter()
    {
        var factory = new CliAdapterFactory(new ICliToolAdapter[] { CreateAdapter() });

        Assert.IsType<ClaudeCodeAdapter>(factory.GetAdapter(new CliToolConfig { Id = "claude-code" }));
        Assert.IsType<CodexAdapter>(factory.GetAdapter(new CliToolConfig { Id = "codex" }));
        Assert.IsType<OpenCodeAdapter>(factory.GetAdapter(new CliToolConfig { Id = "opencode" }));
        Assert.IsType<GenericCliAdapter>(factory.GetAdapter(new CliToolConfig { Id = "copilot" }));
        Assert.Null(factory.GetAdapter(new CliToolConfig { Id = "not-a-cli" }));
    }

    [Fact]
    public void AddServicesFromAssemblies_RegistersCatalogServiceAndGenericAdapter()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.Configure<CliCatalogOptions>(_ => { });
        services.AddServicesFromAssemblies("WebCodeCli.Domain");
        using var provider = services.BuildServiceProvider();

        Assert.IsType<CliCatalogService>(provider.GetRequiredService<ICliCatalogService>());
        Assert.Contains(provider.GetServices<ICliToolAdapter>(), adapter => adapter is GenericCliAdapter);
    }

    private static GenericCliAdapter CreateAdapter()
    {
        var catalog = new CliCatalogService(
            Options.Create(new CliCatalogOptions()),
            NullLogger<CliCatalogService>.Instance,
            _ => "/usr/bin/fake");

        return new GenericCliAdapter(catalog);
    }
}
