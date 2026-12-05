using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WebCodeCli.Domain.Common.Extensions;
using WebCodeCli.Domain.Common.Options;
using WebCodeCli.Domain.Domain.Service;

namespace WebCodeCli.Domain.Tests;

public sealed class SystemMetricsServiceTests
{
    [Fact]
    public void GetHealth_ReturnsOkStatusWithVersionAndUptime()
    {
        var service = CreateService(new SystemMetricsOptions());

        var health = service.GetHealth();

        Assert.Equal("ok", health.Status);
        Assert.False(string.IsNullOrWhiteSpace(health.Version));
        Assert.True(health.UptimeSeconds >= 0);
        Assert.True(health.SampledAt > DateTimeOffset.MinValue);
    }

    [Fact]
    public void GetSnapshot_ReturnsBoundedNonNegativeMetrics()
    {
        var service = CreateService(new SystemMetricsOptions());

        var snapshot = service.GetSnapshot();

        Assert.Equal("ok", snapshot.Health.Status);
        Assert.True(snapshot.Cpu.LogicalProcessorCount > 0);
        Assert.True(snapshot.Cpu.ProcessCpuSeconds >= 0);
        Assert.True(snapshot.Memory.TotalBytes >= 0);
        Assert.True(snapshot.Memory.UsedBytes >= 0);
        Assert.InRange(snapshot.Memory.UsedPercent, 0, 100);
        Assert.True(snapshot.Memory.ProcessWorkingSetBytes >= 0);
        Assert.True(snapshot.Memory.GcHeapBytes >= 0);
        Assert.True(snapshot.SampledAtMs > 0);
        Assert.True(snapshot.DurationMs >= 0);
    }

    [Fact]
    public void GetSnapshot_HidesHostDetailsByDefault()
    {
        var service = CreateService(new SystemMetricsOptions());

        var host = service.GetSnapshot().Host;

        Assert.Contains(host.Os, new[] { "windows", "linux", "macos", "unknown" });
        Assert.Null(host.OsVersion);
        Assert.Null(host.Architecture);
        Assert.Null(host.Hostname);
    }

    [Fact]
    public void GetSnapshot_IncludesHostDetailsWhenEnabled()
    {
        var service = CreateService(new SystemMetricsOptions { IncludeHostDetails = true });

        var host = service.GetSnapshot().Host;

        Assert.False(string.IsNullOrWhiteSpace(host.OsVersion));
        Assert.False(string.IsNullOrWhiteSpace(host.Architecture));
        Assert.False(string.IsNullOrWhiteSpace(host.Hostname));
    }

    [Fact]
    public void AddServicesFromAssemblies_RegistersSystemMetricsService()
    {
        var services = new ServiceCollection();
        services.Configure<SystemMetricsOptions>(_ => { });
        services.AddServicesFromAssemblies("WebCodeCli.Domain");
        using var provider = services.BuildServiceProvider();

        var service = provider.GetRequiredService<ISystemMetricsService>();

        Assert.IsType<SystemMetricsService>(service);
    }

    private static SystemMetricsService CreateService(SystemMetricsOptions options)
    {
        return new SystemMetricsService(Options.Create(options));
    }
}
