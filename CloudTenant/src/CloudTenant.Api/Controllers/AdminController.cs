using CloudTenant.Application.DTOs;
using CloudTenant.Application.Interfaces;
using CloudTenant.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace CloudTenant.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AdminController : ControllerBase
{
    private readonly ITenantService _tenantService;
    private readonly IAuditService _auditService;
    private readonly ILogger<AdminController> _logger;

    public AdminController(
        ITenantService tenantService,
        IAuditService auditService,
        ILogger<AdminController> logger)
    {
        _tenantService = tenantService;
        _auditService = auditService;
        _logger = logger;
    }

    // BUG #21: No authentication/authorization on admin endpoints
    [HttpGet("tenants")]
    public async Task<ActionResult<IEnumerable<TenantDto>>> GetAllTenants(CancellationToken cancellationToken)
    {
        // Cross-tenant access for admin dashboard
        var tenants = await _tenantService.GetAllTenantsAsync(cancellationToken);
        return Ok(tenants);
    }

    [HttpGet("audit-logs")]
    public async Task<ActionResult<IEnumerable<AuditLogEntry>>> GetAuditLogs(
        [FromQuery] Guid? tenantId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken cancellationToken)
    {
        // BUG #20: Date parameters not validated for timezone
        // BUG #24: Audit logs can be read but integrity isn't verified
        var logs = await _auditService.GetLogsAsync(tenantId, from, to, cancellationToken);
        return Ok(logs);
    }

    [HttpPost("tenants/{id:guid}/suspend")]
    public async Task<IActionResult> SuspendTenant(Guid id, CancellationToken cancellationToken)
    {
        await _tenantService.DeactivateTenantAsync(id, "Suspended by admin", cancellationToken);
        return NoContent();
    }
}
