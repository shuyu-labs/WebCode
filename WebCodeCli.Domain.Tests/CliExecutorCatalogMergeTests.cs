using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WebCodeCli.Domain.Common.Options;
using WebCodeCli.Domain.Domain.Service;
using WebCodeCli.Domain.Domain.Service.Adapters;

namespace WebCodeCli.Domain.Tests;

public sealed class CliExecutorCatalogMergeTests
{
    [Fact]
    public void GetAvailableTools_AppendsCatalogToolsWhenServiceProviderProvidesCatalog()
    {
        var catalog = new CliCatalogService(
            Options.Create(new CliCatalogOptions()),
            NullLogger<CliCatalogService>.Instance,
            _ => "/usr/bin/fake");

        var services = new ServiceCollection();
        services.AddSingleton<ICliCatalogService>(catalog);
        using var provider = services.BuildServiceProvider();

        var service = new CliExecutorService(
            NullLogger<CliExecutorService>.Instance,
            Options.Create(new CliToolsOption
            {
                TempWorkspaceRoot = Path.Combine(Path.GetTempPath(), "WebCodeCli.Tests", Guid.NewGuid().ToString("N")),
                Tools = []
            }),
            NullLogger<PersistentProcessManager>.Instance,
            provider,
            null!,
            null!,
            null!);

        var tools = service.GetAvailableTools();

        Assert.Contains(tools, tool => tool.Id == "copilot");
        Assert.Contains(tools, tool => tool.Id == "codebuddy");
        Assert.Contains(tools, tool => tool.Id == "pi");
        Assert.DoesNotContain(tools, tool => tool.Id == "claude-code");
    }

    [Fact]
    public void GetAvailableTools_ReturnsOnlyConfiguredToolsWhenCatalogNotRegistered()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();

        var service = new CliExecutorService(
            NullLogger<CliExecutorService>.Instance,
            Options.Create(new CliToolsOption
            {
                TempWorkspaceRoot = Path.Combine(Path.GetTempPath(), "WebCodeCli.Tests", Guid.NewGuid().ToString("N")),
                Tools = []
            }),
            NullLogger<PersistentProcessManager>.Instance,
            provider,
            null!,
            null!,
            null!);

        Assert.Empty(service.GetAvailableTools());
    }
}
