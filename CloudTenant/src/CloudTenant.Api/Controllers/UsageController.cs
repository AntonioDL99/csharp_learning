using CloudTenant.Application.DTOs;
using CloudTenant.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace CloudTenant.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsageController : ControllerBase
{
    private readonly IUsageService _usageService;
    private readonly ILogger<UsageController> _logger;

    public UsageController(IUsageService usageService, ILogger<UsageController> logger)
    {
        _usageService = usageService;
        _logger = logger;
    }

    [HttpPost("record")]
    public async Task<IActionResult> RecordUsage([FromBody] RecordUsageRequest request, CancellationToken cancellationToken)
    {
        // BUG #5: Race condition on concurrent usage recording
        // Multiple requests can cause lost updates
        await _usageService.RecordUsageAsync(request, cancellationToken);
        return Ok();
    }

    [HttpGet]
    public async Task<ActionResult<UsageDto>> GetUsage(
        [FromQuery] string usageType,
        [FromQuery] DateTime periodStart,
        [FromQuery] DateTime periodEnd,
        CancellationToken cancellationToken)
    {
        // BUG #20: No timezone handling - dates interpreted as local
        var usage = await _usageService.GetUsageAsync(usageType, periodStart, periodEnd, cancellationToken);
        return Ok(usage);
    }

    [HttpGet("summary")]
    public async Task<ActionResult<UsageSummaryDto>> GetSummary(CancellationToken cancellationToken)
    {
        var summary = await _usageService.GetUsageSummaryAsync(cancellationToken);
        return Ok(summary);
    }
}
