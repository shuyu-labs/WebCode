using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WebCodeCli.Controllers;
using WebCodeCli.Domain.Common.Options;
using WebCodeCli.Domain.Domain.Service;
using Xunit;

namespace WebCodeCli.Tests;

public sealed class SystemControllerTests
{
    [Fact]
    public void Health_ReturnsOkWithHealthSnapshot()
    {
        var controller = CreateController(new SystemMetricsOptions());

        var result = controller.Health();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var health = Assert.IsType<SystemHealthSnapshot>(ok.Value);
        Assert.Equal("ok", health.Status);
        Assert.False(string.IsNullOrWhiteSpace(health.Version));
    }

    [Fact]
    public void Metrics_ReturnsOkWhenEnabled()
    {
        var controller = CreateController(new SystemMetricsOptions { Enabled = true });

        var result = controller.Metrics();

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.IsType<SystemMetricsSnapshot>(ok.Value);
    }

    [Fact]
    public void Metrics_ReturnsNotFoundWhenDisabled()
    {
        var controller = CreateController(new SystemMetricsOptions { Enabled = false });

        var result = controller.Metrics();

        Assert.IsType<NotFoundResult>(result.Result);
    }

    private static SystemController CreateController(SystemMetricsOptions options)
    {
        return new SystemController(
            new StubMetricsService(),
            Options.Create(options),
            NullLogger<SystemController>.Instance);
    }

    private sealed class StubMetricsService : ISystemMetricsService
    {
        public SystemHealthSnapshot GetHealth() => new()
        {
            Status = "ok",
            Version = "0.2.15",
            UptimeSeconds = 12,
            SampledAt = DateTimeOffset.UtcNow
        };

        public SystemMetricsSnapshot GetSnapshot() => new()
        {
            Health = GetHealth(),
            SampledAtMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        };
    }
}
