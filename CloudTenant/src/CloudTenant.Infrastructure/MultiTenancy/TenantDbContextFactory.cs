using CloudTenant.Application.Interfaces;
using CloudTenant.Domain.Entities;
using CloudTenant.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace CloudTenant.Infrastructure.MultiTenancy;

public interface ITenantDbContextFactory
{
    ApplicationDbContext CreateDbContext(Guid tenantId);
    Task<string> GetConnectionStringAsync(Guid tenantId, CancellationToken cancellationToken = default);
}

// BUG #17: Connection string injection - tenant-controlled values used in connection string
public class TenantDbContextFactory : ITenantDbContextFactory
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ITenantContext _tenantContext;
    private readonly ApplicationDbContext _masterContext;

    public TenantDbContextFactory(
        IServiceProvider serviceProvider,
        ITenantContext tenantContext,
        ApplicationDbContext masterContext)
    {
        _serviceProvider = serviceProvider;
        _tenantContext = tenantContext;
        _masterContext = masterContext;
    }

    public ApplicationDbContext CreateDbContext(Guid tenantId)
    {
        var connectionString = GetConnectionStringAsync(tenantId, CancellationToken.None).GetAwaiter().GetResult();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(connectionString)
            .Options;

        return new ApplicationDbContext(options);
    }

    // BUG #17: Connection string injection vulnerability
    public async Task<string> GetConnectionStringAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        var tenant = await _masterContext.Tenants
            .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);

        if (tenant == null)
        {
            throw new InvalidOperationException($"Tenant {tenantId} not found");
        }

        // BUG: DatabaseName comes from tenant data and is not sanitized
        // Malicious tenant could inject SQL or path traversal
        var databaseName = tenant.DatabaseName ?? tenant.Subdomain;

        // BUG: No validation of databaseName - could contain ../../../etc/passwd or similar
        return $"Data Source=./data/tenants/{databaseName}.db";
    }
}
