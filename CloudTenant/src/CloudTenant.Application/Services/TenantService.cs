using CloudTenant.Application.DTOs;
using CloudTenant.Application.Interfaces;
using CloudTenant.Domain.Entities;
using CloudTenant.Domain.Events;
using CloudTenant.Domain.Exceptions;
using CloudTenant.Domain.Interfaces;

namespace CloudTenant.Application.Services;

public interface ITenantService
{
    Task<TenantDto> CreateTenantAsync(CreateTenantRequest request, CancellationToken cancellationToken = default);
    Task<TenantDto?> GetTenantAsync(Guid tenantId, CancellationToken cancellationToken = default);
    Task<IEnumerable<TenantDto>> GetAllTenantsAsync(CancellationToken cancellationToken = default);
    Task<TenantDto> UpdateTenantAsync(Guid tenantId, UpdateTenantRequest request, CancellationToken cancellationToken = default);
    Task DeactivateTenantAsync(Guid tenantId, string reason, CancellationToken cancellationToken = default);
    Task DeleteTenantAsync(Guid tenantId, CancellationToken cancellationToken = default);
}

public class TenantService : ITenantService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICacheService _cacheService;
    private readonly IEventBus _eventBus;
    private readonly IAuditService _auditService;

    public TenantService(
        IUnitOfWork unitOfWork,
        ICacheService cacheService,
        IEventBus eventBus,
        IAuditService auditService)
    {
        _unitOfWork = unitOfWork;
        _cacheService = cacheService;
        _eventBus = eventBus;
        _auditService = auditService;
    }

    public async Task<TenantDto> CreateTenantAsync(CreateTenantRequest request, CancellationToken cancellationToken = default)
    {
        // Check if subdomain already exists
        if (await _unitOfWork.Tenants.SubdomainExistsAsync(request.Subdomain, cancellationToken))
        {
            throw new DomainException("SUBDOMAIN_EXISTS", $"Subdomain '{request.Subdomain}' is already taken");
        }

        var plan = Enum.Parse<SubscriptionPlan>(request.Plan, ignoreCase: true);
        var limits = GetPlanLimits(plan);

        var tenant = new Tenant
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            Subdomain = request.Subdomain.ToLowerInvariant(),
            Status = TenantStatus.Pending,
            Plan = plan,
            SubscriptionStartDate = DateTime.UtcNow,
            MonthlyRate = GetPlanRate(plan),
            MaxUsers = limits.maxUsers,
            MaxProjects = limits.maxProjects,
            MaxStorageBytes = limits.maxStorage,
            CreatedAt = DateTime.UtcNow,
            DatabaseName = $"tenant_{request.Subdomain.ToLowerInvariant()}"
        };

        await _unitOfWork.Tenants.AddAsync(tenant, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Create admin user
        var adminUser = new User
        {
            Id = Guid.NewGuid(),
            TenantId = tenant.Id,
            Email = request.AdminEmail,
            PasswordHash = HashPassword(request.AdminPassword),
            FirstName = "Admin",
            LastName = "User",
            Role = UserRole.Owner,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.Users.AddAsync(adminUser, cancellationToken);
        tenant.CurrentUserCount = 1;
        tenant.Status = TenantStatus.Active;
        tenant.ActivatedAt = DateTime.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _eventBus.PublishAsync(new TenantCreatedEvent(tenant.Id, tenant.Name, tenant.Subdomain), cancellationToken);
        await _auditService.LogAsync("TenantCreated", "Tenant", tenant.Id, null, tenant, cancellationToken);

        return MapToDto(tenant);
    }

    public async Task<TenantDto?> GetTenantAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        // BUG #3: Cache key collision - missing tenant isolation in cache key
        var cacheKey = $"tenant_{tenantId}";

        return await _cacheService.GetOrSetAsync(cacheKey, async () =>
        {
            var tenant = await _unitOfWork.Tenants.GetByIdAsync(tenantId, cancellationToken);
            return tenant != null ? MapToDto(tenant) : null;
        }, TimeSpan.FromMinutes(5), cancellationToken);
    }

    public async Task<IEnumerable<TenantDto>> GetAllTenantsAsync(CancellationToken cancellationToken = default)
    {
        var tenants = await _unitOfWork.Tenants.GetAllAsync(cancellationToken);
        return tenants.Select(MapToDto);
    }

    public async Task<TenantDto> UpdateTenantAsync(Guid tenantId, UpdateTenantRequest request, CancellationToken cancellationToken = default)
    {
        var tenant = await _unitOfWork.Tenants.GetByIdAsync(tenantId, cancellationToken)
            ?? throw new TenantNotFoundException(tenantId);

        var oldValues = MapToDto(tenant);

        if (request.Name != null)
            tenant.Name = request.Name;

        if (request.Plan != null)
        {
            tenant.Plan = Enum.Parse<SubscriptionPlan>(request.Plan, ignoreCase: true);
            tenant.MonthlyRate = GetPlanRate(tenant.Plan);
        }

        if (request.MaxUsers.HasValue)
            tenant.MaxUsers = request.MaxUsers.Value;

        if (request.MaxProjects.HasValue)
            tenant.MaxProjects = request.MaxProjects.Value;

        if (request.MaxStorageBytes.HasValue)
            tenant.MaxStorageBytes = request.MaxStorageBytes.Value;

        tenant.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Tenants.UpdateAsync(tenant, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // BUG #3: Cache not invalidated properly - stale data
        // Missing: await _cacheService.RemoveAsync($"tenant_{tenantId}", cancellationToken);

        await _auditService.LogAsync("TenantUpdated", "Tenant", tenant.Id, oldValues, MapToDto(tenant), cancellationToken);

        return MapToDto(tenant);
    }

    public async Task DeactivateTenantAsync(Guid tenantId, string reason, CancellationToken cancellationToken = default)
    {
        var tenant = await _unitOfWork.Tenants.GetByIdAsync(tenantId, cancellationToken)
            ?? throw new TenantNotFoundException(tenantId);

        tenant.Status = TenantStatus.Deactivated;
        tenant.DeactivatedAt = DateTime.UtcNow;
        tenant.UpdatedAt = DateTime.UtcNow;

        await _unitOfWork.Tenants.UpdateAsync(tenant, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _eventBus.PublishAsync(new TenantDeactivatedEvent(tenantId, reason), cancellationToken);
        await _auditService.LogAsync("TenantDeactivated", "Tenant", tenant.Id, null, new { Reason = reason }, cancellationToken);
    }

    // BUG #13: Tenant deletion with active users - no check for active resources
    public async Task DeleteTenantAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var tenant = await _unitOfWork.Tenants.GetByIdAsync(tenantId, cancellationToken)
            ?? throw new TenantNotFoundException(tenantId);

        // BUG: Should check for active users, projects, pending invoices before deletion
        // This can leave orphan data in tenant-specific databases

        await _unitOfWork.Tenants.DeleteAsync(tenantId, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _cacheService.RemoveAsync($"tenant_{tenantId}", cancellationToken);
        await _auditService.LogAsync("TenantDeleted", "Tenant", tenant.Id, tenant, null, cancellationToken);
    }

    private static (int maxUsers, int maxProjects, long maxStorage) GetPlanLimits(SubscriptionPlan plan) => plan switch
    {
        SubscriptionPlan.Free => (3, 2, 100 * 1024 * 1024L),
        SubscriptionPlan.Starter => (10, 10, 1024 * 1024 * 1024L),
        SubscriptionPlan.Professional => (50, 50, 10L * 1024 * 1024 * 1024),
        SubscriptionPlan.Enterprise => (int.MaxValue, int.MaxValue, 100L * 1024 * 1024 * 1024),
        _ => (3, 2, 100 * 1024 * 1024L)
    };

    private static decimal GetPlanRate(SubscriptionPlan plan) => plan switch
    {
        SubscriptionPlan.Free => 0m,
        SubscriptionPlan.Starter => 29.99m,
        SubscriptionPlan.Professional => 99.99m,
        SubscriptionPlan.Enterprise => 299.99m,
        _ => 0m
    };

    private static string HashPassword(string password)
    {
        // Simplified for demo - in production use proper hashing like BCrypt
        return Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(password + "salt")));
    }

    private static TenantDto MapToDto(Tenant tenant) => new()
    {
        Id = tenant.Id,
        Name = tenant.Name,
        Subdomain = tenant.Subdomain,
        Status = tenant.Status.ToString(),
        Plan = tenant.Plan.ToString(),
        CreatedAt = tenant.CreatedAt,
        ActivatedAt = tenant.ActivatedAt,
        CurrentUserCount = tenant.CurrentUserCount,
        MaxUsers = tenant.MaxUsers,
        CurrentProjectCount = tenant.CurrentProjectCount,
        MaxProjects = tenant.MaxProjects,
        CurrentStorageUsed = tenant.CurrentStorageUsed,
        MaxStorageBytes = tenant.MaxStorageBytes
    };
}
