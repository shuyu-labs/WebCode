using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using WebCodeCli.Domain.Common.Options;
using WebCodeCli.Domain.Domain.Service;

namespace WebCodeCli.Controllers;

/// <summary>
/// 系统健康与指标接口：health 供部署探针匿名访问，metrics 需登录且可配置关闭。
/// </summary>
[ApiController]
[Route("api/system")]
public sealed class SystemController : ControllerBase
{
    private readonly ISystemMetricsService _metricsService;
    private readonly SystemMetricsOptions _options;
    private readonly ILogger<SystemController> _logger;

    public SystemController(
        ISystemMetricsService metricsService,
        IOptions<SystemMetricsOptions> options,
        ILogger<SystemController> logger)
    {
        _metricsService = metricsService;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// 轻量健康检查：只返回状态、版本与运行时长，不含主机或进程信息。
    /// </summary>
    [HttpGet("health")]
    [AllowAnonymous]
    public ActionResult<SystemHealthSnapshot> Health()
    {
        return Ok(_metricsService.GetHealth());
    }

    /// <summary>
    /// 系统指标快照：包含 CPU、内存与受限的主机信息。
    /// </summary>
    [HttpGet("metrics")]
    [Authorize]
    public ActionResult<SystemMetricsSnapshot> Metrics()
    {
        if (!_options.Enabled)
        {
            return NotFound();
        }

        try
        {
            return Ok(_metricsService.GetSnapshot());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "获取系统指标失败");
            return StatusCode(500, new { Error = "获取系统指标失败" });
        }
    }
}
