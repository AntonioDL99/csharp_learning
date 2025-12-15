using CloudTenant.Application.DTOs;
using CloudTenant.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace CloudTenant.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TenantsController : ControllerBase
{
    private readonly ITenantService _tenantService;
    private readonly ILogger<TenantsController> _logger;

    public TenantsController(ITenantService tenantService, ILogger<TenantsController> logger)
    {
        _tenantService = tenantService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<TenantDto>>> GetAll(CancellationToken cancellationToken)
    {
        // BUG #21: No authorization check - any user can list all tenants
        var tenants = await _tenantService.GetAllTenantsAsync(cancellationToken);
        return Ok(tenants);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TenantDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var tenant = await _tenantService.GetTenantAsync(id, cancellationToken);

        if (tenant == null)
        {
            return NotFound();
        }

        return Ok(tenant);
    }

    [HttpPost]
    public async Task<ActionResult<TenantDto>> Create([FromBody] CreateTenantRequest request, CancellationToken cancellationToken)
    {
        // BUG #25: Validation edge cases - no validation on request
        // Subdomain could contain invalid characters or be too long

        var tenant = await _tenantService.CreateTenantAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = tenant.Id }, tenant);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TenantDto>> Update(Guid id, [FromBody] UpdateTenantRequest request, CancellationToken cancellationToken)
    {
        var tenant = await _tenantService.UpdateTenantAsync(id, request, cancellationToken);
        return Ok(tenant);
    }

    [HttpPost("{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, [FromBody] DeactivateTenantRequest request, CancellationToken cancellationToken)
    {
        await _tenantService.DeactivateTenantAsync(id, request.Reason, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        // BUG #13: No check for active users before deletion
        await _tenantService.DeleteTenantAsync(id, cancellationToken);
        return NoContent();
    }
}

public record DeactivateTenantRequest
{
    public string Reason { get; init; } = string.Empty;
}
