using CloudTenant.Application.DTOs;
using CloudTenant.Application.Interfaces;
using CloudTenant.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace CloudTenant.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BillingController : ControllerBase
{
    private readonly IBillingService _billingService;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<BillingController> _logger;

    public BillingController(
        IBillingService billingService,
        ITenantContext tenantContext,
        ILogger<BillingController> logger)
    {
        _billingService = billingService;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    [HttpPost("invoices/generate")]
    public async Task<ActionResult<InvoiceDto>> GenerateInvoice([FromBody] GenerateInvoiceRequest request, CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId
            ?? throw new InvalidOperationException("Tenant context not set");

        var invoice = await _billingService.GenerateInvoiceAsync(
            tenantId,
            request.PeriodStart,
            request.PeriodEnd,
            cancellationToken);

        return Ok(invoice);
    }

    [HttpGet("invoices/{id:guid}")]
    public async Task<ActionResult<InvoiceDto>> GetInvoice(Guid id, CancellationToken cancellationToken)
    {
        var invoice = await _billingService.GetInvoiceAsync(id, cancellationToken);

        if (invoice == null)
        {
            return NotFound();
        }

        return Ok(invoice);
    }

    [HttpGet("invoices")]
    public async Task<ActionResult<IEnumerable<InvoiceDto>>> GetInvoices(CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId
            ?? throw new InvalidOperationException("Tenant context not set");

        var invoices = await _billingService.GetTenantInvoicesAsync(tenantId, cancellationToken);
        return Ok(invoices);
    }

    [HttpPost("invoices/pay")]
    public async Task<ActionResult<InvoiceDto>> ProcessPayment([FromBody] ProcessPaymentRequest request, CancellationToken cancellationToken)
    {
        // BUG #8: No validation that idempotency key is unique per payment attempt
        // Multiple concurrent requests with same key could cause double charge
        var invoice = await _billingService.ProcessPaymentAsync(request, cancellationToken);
        return Ok(invoice);
    }

    [HttpGet("proration")]
    public async Task<ActionResult<decimal>> CalculateProration([FromQuery] string newPlan, CancellationToken cancellationToken)
    {
        var tenantId = _tenantContext.TenantId
            ?? throw new InvalidOperationException("Tenant context not set");

        // BUG #6: Proration calculation uses float internally
        var amount = await _billingService.CalculateProrationAsync(tenantId, newPlan, cancellationToken);
        return Ok(amount);
    }
}

public record GenerateInvoiceRequest
{
    public DateTime PeriodStart { get; init; }
    public DateTime PeriodEnd { get; init; }
}
