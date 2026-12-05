using WebCodeCli.Domain.Domain.Service;

namespace WebCodeCli.Domain.Tests;

public sealed class SystemMetricsFormattersTests
{
    [Theory]
    [InlineData(-5, 0)]
    [InlineData(0, 0)]
    [InlineData(42.5, 42.5)]
    [InlineData(100, 100)]
    [InlineData(150, 100)]
    public void ClampPercent_KeepsValueWithinRange(double input, double expected)
    {
        Assert.Equal(expected, SystemMetricsFormatters.ClampPercent(input));
    }

    [Fact]
    public void ClampPercent_ReturnsZeroForNaN()
    {
        Assert.Equal(0d, SystemMetricsFormatters.ClampPercent(double.NaN));
    }

    [Theory]
    [InlineData(1000, 2000, 1)]
    [InlineData(5000, 1000, 0)]
    [InlineData(1000, 45000, 44)]
    public void ComputeUptimeSeconds_NeverNegative(long start, long now, long expected)
    {
        Assert.Equal(expected, SystemMetricsFormatters.ComputeUptimeSeconds(start, now));
    }

    [Theory]
    [InlineData(0, "0 B")]
    [InlineData(512, "512 B")]
    [InlineData(1024, "1 KiB")]
    [InlineData(1536, "1.5 KiB")]
    [InlineData(1048576, "1 MiB")]
    public void FormatBytes_UsesBinaryUnits(long bytes, string expected)
    {
        Assert.Equal(expected, SystemMetricsFormatters.FormatBytes(bytes));
    }

    [Theory]
    [InlineData(0, "0m")]
    [InlineData(59, "0h 00m")]
    [InlineData(3600, "1h 00m")]
    [InlineData(90061, "1d 01h 01m")]
    public void FormatUptime_RendersDaysHoursMinutes(long seconds, string expected)
    {
        Assert.Equal(expected, SystemMetricsFormatters.FormatUptime(seconds));
    }

    [Fact]
    public void ResolveOsId_ReturnsKnownPlatform()
    {
        var os = SystemMetricsFormatters.ResolveOsId();

        Assert.Contains(os, new[] { "windows", "linux", "macos", "unknown" });
    }
}
