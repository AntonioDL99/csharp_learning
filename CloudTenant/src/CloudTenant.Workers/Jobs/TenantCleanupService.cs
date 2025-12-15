using CloudTenant.Application.Interfaces;
using CloudTenant.Application.Services;
using CloudTenant.Domain.Entities;
using CloudTenant.Domain.Interfaces;

namespace CloudTenant.Workers.Jobs;

public class TenantCleanupService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<TenantCleanupService> _logger;

    public TenantCleanupService(IServiceProvider serviceProvider, ILogger<TenantCleanupService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Tenant Cleanup Service starting");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupDeactivatedTenantsAsync(stoppingToken);
                await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in tenant cleanup service");
            }
        }
    }

    private async Task CleanupDeactivatedTenantsAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var tenantRepository = scope.ServiceProvider.GetRequiredService<ITenantRepository>();
        var tenantService = scope.ServiceProvider.GetRequiredService<ITenantService>();

        var tenants = await tenantRepository.GetAllAsync(cancellationToken);

        foreach (var tenant in tenants)
        {
            // BUG #13: Tenant deletion with active users
            // Should check for active resources before deletion
            if (ShouldDeleteTenant(tenant))
            {
                _logger.LogInformation("Deleting deactivated tenant {TenantId} - {TenantName}",
                    tenant.Id, tenant.Name);

                // BUG #13: No check for active users, pending invoices, or files
                // This can leave orphan data
                await tenantService.DeleteTenantAsync(tenant.Id, cancellationToken);
            }
        }
    }

    private static bool ShouldDeleteTenant(Tenant tenant)
    {
        // Delete tenants deactivated for more than 30 days
        if (tenant.Status == TenantStatus.Deactivated && tenant.DeactivatedAt.HasValue)
        {
            var daysSinceDeactivation = (DateTime.UtcNow - tenant.DeactivatedAt.Value).Days;
            return daysSinceDeactivation > 30;
        }

        return false;
    }
}
