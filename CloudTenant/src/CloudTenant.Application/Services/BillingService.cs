using CloudTenant.Application.DTOs;
using CloudTenant.Application.Interfaces;
using CloudTenant.Domain.Entities;
using CloudTenant.Domain.Events;
using CloudTenant.Domain.Exceptions;
using CloudTenant.Domain.Interfaces;

namespace CloudTenant.Application.Services;

public interface IBillingService
{
    Task<InvoiceDto> GenerateInvoiceAsync(Guid tenantId, DateTime periodStart, DateTime periodEnd, CancellationToken cancellationToken = default);
    Task<InvoiceDto?> GetInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken = default);
    Task<IEnumerable<InvoiceDto>> GetTenantInvoicesAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<InvoiceDto> ProcessPaymentAsync(ProcessPaymentRequest request, CancellationToken cancellationToken = default);
    Task<decimal> CalculateProrationAsync(Guid tenantId, string newPlan, CancellationToken cancellationToken = default);
}

public class BillingService : IBillingService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IEventBus _eventBus;
    private readonly IAuditService _auditService;
    private readonly ICacheService _cacheService;

    // BUG #12: Idempotency key collision - using simple dictionary with no cleanup
    private static readonly Dictionary<string, Guid> _processedPayments = new();

    public BillingService(
        IUnitOfWork unitOfWork,
        IEventBus eventBus,
        IAuditService auditService,
        ICacheService cacheService)
    {
        _unitOfWork = unitOfWork;
        _eventBus = eventBus;
        _auditService = auditService;
        _cacheService = cacheService;
    }

    public async Task<InvoiceDto> GenerateInvoiceAsync(Guid tenantId, DateTime periodStart, DateTime periodEnd, CancellationToken cancellationToken = default)
    {
        var tenant = await _unitOfWork.Tenants.GetByIdAsync(tenantId, cancellationToken)
            ?? throw new TenantNotFoundException(tenantId);

        var invoice = new Invoice
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            InvoiceNumber = GenerateInvoiceNumber(),
            BillingPeriodStart = periodStart,
            BillingPeriodEnd = periodEnd,
            Status = InvoiceStatus.Draft,
            CreatedAt = DateTime.UtcNow,
            DueDate = periodEnd.AddDays(30)
        };

        // Calculate line items
        var lineItems = new List<InvoiceLineItem>();

        // Base subscription
        var daysInPeriod = (periodEnd - periodStart).Days;
        var monthlyRate = tenant.MonthlyRate;

        // BUG #6: Incorrect proration calculation using float
        invoice.ProrationFactor = (float)daysInPeriod / 30.0f;
        var proratedAmount = (decimal)(invoice.ProrationFactor * (float)monthlyRate);

        lineItems.Add(new InvoiceLineItem
        {
            Id = Guid.NewGuid(),
            InvoiceId = invoice.Id,
            Description = $"{tenant.Plan} Plan - {periodStart:MMM d} to {periodEnd:MMM d, yyyy}",
            Quantity = 1,
            UnitPrice = proratedAmount,
            Total = proratedAmount,
            CreatedAt = DateTime.UtcNow
        });

        // Add overage charges if applicable
        var overageCharges = await CalculateOverageChargesAsync(tenant, periodStart, periodEnd, cancellationToken);
        lineItems.AddRange(overageCharges.Select(oc => new InvoiceLineItem
        {
            Id = Guid.NewGuid(),
            InvoiceId = invoice.Id,
            Description = oc.Description,
            Quantity = oc.Quantity,
            UnitPrice = oc.UnitPrice,
            Total = oc.Total,
            UsageType = oc.UsageType,
            CreatedAt = DateTime.UtcNow
        }));

        invoice.Subtotal = lineItems.Sum(li => li.Total);
        invoice.TaxAmount = invoice.Subtotal * 0.1m; // 10% tax
        invoice.Total = invoice.Subtotal + invoice.TaxAmount;
        invoice.LineItems = lineItems;
        invoice.Status = InvoiceStatus.Pending;

        // Note: In real implementation, save to database
        await _auditService.LogAsync("InvoiceGenerated", "Invoice", invoice.Id, null, invoice, cancellationToken);

        return MapToDto(invoice);
    }

    public async Task<InvoiceDto?> GetInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken = default)
    {
        // Simplified - in real implementation, fetch from database
        await Task.CompletedTask;
        return null;
    }

    public async Task<IEnumerable<InvoiceDto>> GetTenantInvoicesAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        // Simplified - in real implementation, fetch from database
        await Task.CompletedTask;
        return Enumerable.Empty<InvoiceDto>();
    }

    // BUG #8: Double charge on retry - idempotency key check is flawed
    public async Task<InvoiceDto> ProcessPaymentAsync(ProcessPaymentRequest request, CancellationToken cancellationToken = default)
    {
        // BUG: Race condition in idempotency check - not thread-safe
        if (_processedPayments.ContainsKey(request.IdempotencyKey))
        {
            var existingInvoiceId = _processedPayments[request.IdempotencyKey];
            var existing = await GetInvoiceAsync(existingInvoiceId, cancellationToken);
            if (existing != null) return existing;
        }

        // BUG: Another thread could process same payment between check and add
        // Simulating payment processing
        await Task.Delay(100, cancellationToken); // Simulate external API call

        // BUG: Payment might be processed twice if two requests come in simultaneously
        var invoice = new Invoice
        {
            Id = Guid.NewGuid(),
            Status = InvoiceStatus.Paid,
            PaidAt = DateTime.UtcNow,
            PaymentReference = request.PaymentReference,
            IdempotencyKey = request.IdempotencyKey,
            CreatedAt = DateTime.UtcNow
        };

        // BUG: Dictionary is not thread-safe
        _processedPayments[request.IdempotencyKey] = invoice.Id;

        await _eventBus.PublishAsync(
            new InvoicePaidEvent(invoice.Id, invoice.TenantId, invoice.Total),
            cancellationToken);

        return MapToDto(invoice);
    }

    // BUG #6: Proration uses float arithmetic causing precision loss
    public async Task<decimal> CalculateProrationAsync(Guid tenantId, string newPlan, CancellationToken cancellationToken = default)
    {
        var tenant = await _unitOfWork.Tenants.GetByIdAsync(tenantId, cancellationToken)
            ?? throw new TenantNotFoundException(tenantId);

        var currentPlanRate = tenant.MonthlyRate;
        var newPlanRate = GetPlanRate(Enum.Parse<SubscriptionPlan>(newPlan, ignoreCase: true));

        var today = DateTime.UtcNow;
        var billingCycleStart = new DateTime(today.Year, today.Month, 1);
        var billingCycleEnd = billingCycleStart.AddMonths(1);
        var daysRemaining = (billingCycleEnd - today).Days;
        var totalDays = (billingCycleEnd - billingCycleStart).Days;

        // BUG: Using float causes precision issues
        float prorationFactor = (float)daysRemaining / (float)totalDays;

        // Credit for unused portion of current plan
        float creditAmount = prorationFactor * (float)currentPlanRate;

        // Charge for new plan (remaining days)
        float chargeAmount = prorationFactor * (float)newPlanRate;

        // BUG: Floating point subtraction can introduce errors
        float netAmount = chargeAmount - creditAmount;

        // BUG: Casting back to decimal doesn't fix accumulated errors
        return (decimal)netAmount;
    }

    private async Task<List<(string Description, int Quantity, decimal UnitPrice, decimal Total, string UsageType)>> CalculateOverageChargesAsync(
        Tenant tenant, DateTime periodStart, DateTime periodEnd, CancellationToken cancellationToken)
    {
        var charges = new List<(string Description, int Quantity, decimal UnitPrice, decimal Total, string UsageType)>();

        // Check storage overage
        var storageLimit = tenant.MaxStorageBytes;
        var currentStorage = tenant.CurrentStorageUsed;

        if (currentStorage > storageLimit)
        {
            var overageBytes = currentStorage - storageLimit;
            var overageGb = (int)Math.Ceiling(overageBytes / (1024.0 * 1024 * 1024));
            var overageCharge = overageGb * 0.10m;

            charges.Add((
                $"Storage overage ({overageGb} GB)",
                overageGb,
                0.10m,
                overageCharge,
                "StorageOverage"
            ));
        }

        await Task.CompletedTask;
        return charges;
    }

    private static decimal GetPlanRate(SubscriptionPlan plan) => plan switch
    {
        SubscriptionPlan.Free => 0m,
        SubscriptionPlan.Starter => 29.99m,
        SubscriptionPlan.Professional => 99.99m,
        SubscriptionPlan.Enterprise => 299.99m,
        _ => 0m
    };

    private static string GenerateInvoiceNumber()
    {
        return $"INV-{DateTime.UtcNow:yyyyMM}-{Guid.NewGuid().ToString()[..8].ToUpperInvariant()}";
    }

    private static InvoiceDto MapToDto(Invoice invoice) => new()
    {
        Id = invoice.Id,
        TenantId = invoice.TenantId,
        InvoiceNumber = invoice.InvoiceNumber,
        BillingPeriodStart = invoice.BillingPeriodStart,
        BillingPeriodEnd = invoice.BillingPeriodEnd,
        Subtotal = invoice.Subtotal,
        TaxAmount = invoice.TaxAmount,
        Total = invoice.Total,
        Status = invoice.Status.ToString(),
        DueDate = invoice.DueDate,
        PaidAt = invoice.PaidAt,
        LineItems = invoice.LineItems.Select(li => new InvoiceLineItemDto
        {
            Description = li.Description,
            Quantity = li.Quantity,
            UnitPrice = li.UnitPrice,
            Total = li.Total
        }).ToList()
    };
}
