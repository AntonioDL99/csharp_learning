using CloudTenant.Application.DTOs;
using CloudTenant.Application.Interfaces;
using CloudTenant.Domain.Entities;
using CloudTenant.Domain.Events;
using CloudTenant.Domain.Exceptions;
using CloudTenant.Domain.Interfaces;

namespace CloudTenant.Application.Services;

public interface IUsageService
{
    Task RecordUsageAsync(RecordUsageRequest request, CancellationToken cancellationToken = default);
    Task<UsageDto> GetUsageAsync(string usageType, DateTime periodStart, DateTime periodEnd, CancellationToken cancellationToken = default);
    Task<UsageSummaryDto> GetUsageSummaryAsync(CancellationToken cancellationToken = default);
}

public class UsageService : IUsageService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITenantContext _tenantContext;
    private readonly IEventBus _eventBus;

    // BUG #9: Connection pool exhaustion - new connection per request (simulated)
    private readonly List<object> _activeConnections = new();

    public UsageService(
        IUnitOfWork unitOfWork,
        ITenantContext tenantContext,
        IEventBus eventBus)
    {
        _unitOfWork = unitOfWork;
        _tenantContext = tenantContext;
        _eventBus = eventBus;
    }

    // BUG #5: Race condition on usage metering
    public async Task RecordUsageAsync(RecordUsageRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId
            ?? throw new DomainException("NO_TENANT", "Tenant context is not set");

        var usageType = Enum.Parse<UsageType>(request.UsageType, ignoreCase: true);

        // BUG #9: Simulating connection leak
        var connection = new object();
        _activeConnections.Add(connection);
        // BUG: Connection never removed from list - memory leak

        var usageRecord = new UsageRecord
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Type = usageType,
            Quantity = request.Quantity,
            RecordedAt = DateTime.UtcNow,
            Metadata = request.Metadata,
            CreatedAt = DateTime.UtcNow
        };

        // BUG #5: Race condition - read-modify-write without locking
        // Get current running total
        var tenant = await _unitOfWork.Tenants.GetByIdAsync(tenantId, cancellationToken);
        if (tenant == null) throw new TenantNotFoundException(tenantId);

        // BUG: Another concurrent request could read the same value
        // and both would calculate based on stale data
        var currentTotal = await GetCurrentUsageTotalAsync(tenantId, usageType, cancellationToken);

        // Simulate some processing time where race condition can occur
        await Task.Delay(10, cancellationToken);

        // BUG: This update is not atomic - can lose concurrent updates
        usageRecord.RunningTotal = currentTotal + request.Quantity;

        // Note: In real implementation, save to database
        // await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _eventBus.PublishAsync(
            new UsageRecordedEvent(tenantId, request.UsageType, request.Quantity),
            cancellationToken);
    }

    public async Task<UsageDto> GetUsageAsync(string usageType, DateTime periodStart, DateTime periodEnd, CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId
            ?? throw new DomainException("NO_TENANT", "Tenant context is not set");

        // Simplified implementation
        await Task.CompletedTask;

        return new UsageDto
        {
            TenantId = tenantId,
            UsageType = usageType,
            TotalQuantity = 0,
            PeriodStart = periodStart,
            PeriodEnd = periodEnd,
            Details = new List<UsageDetailDto>()
        };
    }

    public async Task<UsageSummaryDto> GetUsageSummaryAsync(CancellationToken cancellationToken = default)
    {
        var tenantId = _tenantContext.TenantId
            ?? throw new DomainException("NO_TENANT", "Tenant context is not set");

        var tenant = await _unitOfWork.Tenants.GetByIdAsync(tenantId, cancellationToken)
            ?? throw new TenantNotFoundException(tenantId);

        return new UsageSummaryDto
        {
            TenantId = tenantId,
            TotalUsers = tenant.CurrentUserCount,
            TotalProjects = tenant.CurrentProjectCount,
            TotalStorageBytes = tenant.CurrentStorageUsed,
            TotalApiCalls = 0, // Would be fetched from usage records
            EstimatedCost = CalculateEstimatedCost(tenant)
        };
    }

    private async Task<long> GetCurrentUsageTotalAsync(Guid tenantId, UsageType usageType, CancellationToken cancellationToken)
    {
        // Simplified - in real implementation, query database
        await Task.CompletedTask;
        return 0;
    }

    private static decimal CalculateEstimatedCost(Tenant tenant)
    {
        var baseCost = tenant.MonthlyRate;

        // Calculate overage
        if (tenant.CurrentStorageUsed > tenant.MaxStorageBytes)
        {
            var overageGb = (tenant.CurrentStorageUsed - tenant.MaxStorageBytes) / (1024.0 * 1024 * 1024);
            baseCost += (decimal)(overageGb * 0.10);
        }

        return baseCost;
    }
}
